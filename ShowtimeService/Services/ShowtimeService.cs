using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShowtimeService.Data;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.Internal;
using ShowtimeService.DTOs.Seat;
using ShowtimeService.DTOs.Showtime;
using ShowtimeService.DTOs.Statistics;
using ShowtimeService.Exceptions;
using ShowtimeService.Models;
using ShowtimeService.Repositories.Interface;
using ShowtimeService.Services.Interface;
using ShowtimeService.Repositories;
using ShowtimeService.Infrastructure.RabbitMQ;
using ShowtimeService.Events.Messages;

namespace ShowtimeService.Services
{
    /// <summary>
    /// Service quản lý Showtime - PHASE 1: Core CRUD operations
    /// </summary>
    public class ShowtimeService : IShowtimeService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMovieApiClient _movieClient;
        private readonly ITheaterApiClient _theaterClient;
        private readonly IShowtimeSeatService _seatService;
        private readonly ILogger<ShowtimeService> _logger;
        private readonly ShowtimeDbContext _context;
        private readonly IShowtimeSeatRepository _showtimeSeatRepository;
        private readonly IMessagePublisher _messagePublisher;

        public ShowtimeService(
            IUnitOfWork unitOfWork,
            IMovieApiClient movieClient,
            ITheaterApiClient theaterClient,
            IShowtimeSeatService seatService,
            IShowtimeSeatRepository showtimeSeatRepository,
            ShowtimeDbContext context,
            IMessagePublisher messagePublisher,
            ILogger<ShowtimeService> logger)
        {
            _unitOfWork = unitOfWork;
            _movieClient = movieClient;
            _theaterClient = theaterClient;
            _seatService = seatService;
            _context = context;
            _showtimeSeatRepository = showtimeSeatRepository;
            _messagePublisher = messagePublisher;
            _logger = logger;
        }

        // ===== API #11: CREATE SHOWTIME (ADMIN) =====

        /// <summary>
        /// Tạo suất chiếu mới với auto-generate seats
        /// ✅ Validate movie (MovieService)
        /// ✅ Validate room (TheaterService)
        /// ✅ Check schedule conflicts
        /// ✅ Create Showtime entity
        /// ✅ Auto generate seats (copy từ room layout)
        /// ✅ Transaction-safe
        /// </summary>
        public async Task<ShowtimeDetailDto?> CreateShowtimeAsync(CreateShowtimeDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🎬 Creating showtime: Movie {MovieId}, Room {RoomId}, Start {StartTime}",
                    dto.MovieId, dto.RoomId, dto.StartTime);

                // ===== STEP 1: VALIDATE MOVIE =====
                _logger.LogInformation("📌 Step 1: Validating movie {MovieId}", dto.MovieId);
                
                var movieInfo = await _movieClient.GetMovieInfoAsync(dto.MovieId);
                if (movieInfo == null)
                {
                    _logger.LogWarning("❌ Movie not found: {MovieId}", dto.MovieId);
                    return null;
                }

                var isMovieValid = await _movieClient.ValidateMovieAsync(dto.MovieId);
                if (!isMovieValid)
                {
                    _logger.LogWarning("❌ Movie is not active or valid: {MovieId}", dto.MovieId);
                    return null;
                }

                _logger.LogInformation("✅ Movie validated: {Title} ({Duration}min)", 
                    movieInfo.Title, movieInfo.Duration);

                // ===== STEP 2: VALIDATE ROOM =====
                _logger.LogInformation("📌 Step 2: Validating room {RoomId}", dto.RoomId);
                
                var roomInfo = await _theaterClient.GetRoomInfoAsync(dto.RoomId);
                if (roomInfo == null)
                {
                    _logger.LogWarning("❌ Room not found: {RoomId}", dto.RoomId);
                    return null;
                }

                if (!roomInfo.IsActive)
                {
                    _logger.LogWarning("❌ Room is not active: {RoomId}", dto.RoomId);
                    return null;
                }

                _logger.LogInformation("✅ Room validated: {RoomName} at {CinemaName} ({TotalSeats} seats)",
                    roomInfo.RoomName, roomInfo.CinemaName, roomInfo.TotalSeats);

                // ===== STEP 3: CALCULATE END TIME =====
                var startTime = dto.StartTime;
                var endTime = startTime.AddMinutes(movieInfo.Duration + 15); // +15 phút dọn dẹp

                _logger.LogInformation("⏰ Showtime duration: {Start} → {End} ({Duration}min + 15min cleanup)",
                    startTime.ToString("HH:mm"), endTime.ToString("HH:mm"), movieInfo.Duration);

                // ===== STEP 4: CHECK SCHEDULE CONFLICTS =====
                _logger.LogInformation("📌 Step 3: Checking schedule conflicts in room {RoomId}", dto.RoomId);
                
                var conflicts = await _unitOfWork.Showtimes.GetConflictingShowtimesAsync(
                    dto.RoomId, startTime, endTime);

                if (conflicts.Any())
                {
                    _logger.LogWarning("❌ Schedule conflict detected in room {RoomId}. Conflicts: {Count}",
                        dto.RoomId, conflicts.Count);
                    
                    foreach (var conflict in conflicts)
                    {
                        _logger.LogWarning("  - Showtime {ShowtimeId}: {Start} - {End}",
                            conflict.ShowtimeId, conflict.StartTime, conflict.EndTime);
                    }
                    return null;
                }

                _logger.LogInformation("✅ No schedule conflicts found");

                // ===== STEP 5: CREATE SHOWTIME (WITH TRANSACTION) =====
                await _unitOfWork.BeginTransactionAsync();

                try
                {
                    _logger.LogInformation("📌 Step 4: Creating Showtime entity");

                    var showtime = new Showtime
                    {
                        MovieId = dto.MovieId,
                        RoomId = dto.RoomId,
                        CinemaId = roomInfo.CinemaId,
                        StartTime = startTime,
                        EndTime = endTime,
                        BasePrice = dto.BasePrice,
                        Status = "Active",
                        TotalSeats = roomInfo.TotalSeats,
                        AvailableSeats = roomInfo.TotalSeats,
                        SoldSeats = 0,
                        ReservedSeats = 0,
                        Notes = dto.Notes,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    var createdShowtime = await _unitOfWork.Showtimes.CreateAsync(showtime);
                    await _unitOfWork.SaveChangesAsync();

                    _logger.LogInformation("✅ Showtime created with ID: {ShowtimeId}", 
                        createdShowtime.ShowtimeId);

                    // ===== STEP 6: AUTO GENERATE SEATS =====
                    _logger.LogInformation("📌 Step 5: Generating seats for Showtime {ShowtimeId}",
                        createdShowtime.ShowtimeId);

                    var seatsGenerated = await _seatService.GenerateSeatsForShowtimeAsync(
                        createdShowtime.ShowtimeId,
                        dto.RoomId,
                        dto.BasePrice);

                    if (!seatsGenerated)
                    {
                        _logger.LogError("❌ Failed to generate seats for Showtime {ShowtimeId}",
                            createdShowtime.ShowtimeId);
                        await _unitOfWork.RollbackTransactionAsync();
                        return null;
                    }

                    await _unitOfWork.CommitTransactionAsync();

                    _logger.LogInformation(
                        "✅ Successfully created Showtime {ShowtimeId} with {TotalSeats} seats",
                        createdShowtime.ShowtimeId, createdShowtime.TotalSeats);

                    // ===== STEP 7: BUILD RESPONSE DTO =====
                    var detailDto = new ShowtimeDetailDto
                    {
                        ShowtimeId = createdShowtime.ShowtimeId,
                        
                        // Movie Info
                        MovieId = movieInfo.MovieId,
                        MovieTitle = movieInfo.Title,
                        MoviePosterUrl = movieInfo.PosterUrl,
                        MovieBackdropUrl = movieInfo.BackdropUrl,
                        MovieDuration = movieInfo.Duration,
                        MovieRating = movieInfo.Rating,
                        MovieDescription = movieInfo.Description,
                        MovieGenres = movieInfo.Genres,
                        
                        // Room Info
                        RoomId = roomInfo.RoomId,
                        RoomName = roomInfo.RoomName,
                        RoomType = roomInfo.RoomType,
                        CinemaId = roomInfo.CinemaId,
                        CinemaName = roomInfo.CinemaName,
                        
                        // Showtime Info
                        StartTime = createdShowtime.StartTime,
                        EndTime = createdShowtime.EndTime,
                        BasePrice = createdShowtime.BasePrice,
                        Status = createdShowtime.Status,
                        
                        // Seat Stats
                        TotalSeats = createdShowtime.TotalSeats,
                        SoldSeats = createdShowtime.SoldSeats,
                        ReservedSeats = createdShowtime.ReservedSeats,
                        AvailableSeats = createdShowtime.AvailableSeats,
                        OccupancyRate = 0,
                        
                        Notes = createdShowtime.Notes,
                        CreatedAt = createdShowtime.CreatedAt,
                        UpdatedAt = createdShowtime.UpdatedAt
                    };

                    return detailDto;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error creating showtime, rolling back transaction");
                    await _unitOfWork.RollbackTransactionAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error creating showtime");
                throw;
            }
        }

        // ===== API #2: GET SHOWTIME BY ID (PUBLIC) =====

        /// <summary>
        /// Lấy chi tiết 1 suất chiếu với đầy đủ thông tin movie + room
        /// </summary>
        public async Task<ShowtimeDetailDto?> GetShowtimeByIdAsync(int showtimeId)
        {
            try
            {
                _logger.LogInformation("🔍 Getting showtime detail: {ShowtimeId}", showtimeId);

                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("Showtime not found: {ShowtimeId}", showtimeId);
                    return null;
                }

                // Lấy thông tin movie từ MovieService
                var movieInfo = await _movieClient.GetMovieInfoAsync(showtime.MovieId);
                if (movieInfo == null)
                {
                    _logger.LogWarning("Movie info not found for MovieId: {MovieId}", showtime.MovieId);
                    return null;
                }

                // Lấy thông tin room từ TheaterService
                var roomInfo = await _theaterClient.GetRoomInfoAsync(showtime.RoomId);
                if (roomInfo == null)
                {
                    _logger.LogWarning("Room info not found for RoomId: {RoomId}", showtime.RoomId);
                    return null;
                }

                var occupancyRate = showtime.TotalSeats > 0
                    ? (decimal)showtime.SoldSeats / showtime.TotalSeats * 100
                    : 0;

                var detailDto = new ShowtimeDetailDto
                {
                    ShowtimeId = showtime.ShowtimeId,
                    
                    // Movie Info
                    MovieId = movieInfo.MovieId,
                    MovieTitle = movieInfo.Title,
                    MoviePosterUrl = movieInfo.PosterUrl,
                    MovieBackdropUrl = movieInfo.BackdropUrl,
                    MovieDuration = movieInfo.Duration,
                    MovieRating = movieInfo.Rating,
                    MovieDescription = movieInfo.Description,
                    MovieGenres = movieInfo.Genres,
                    
                    // Room Info
                    RoomId = roomInfo.RoomId,
                    RoomName = roomInfo.RoomName,
                    RoomType = roomInfo.RoomType,
                    CinemaId = roomInfo.CinemaId,
                    CinemaName = roomInfo.CinemaName,
                    
                    // Showtime Info
                    StartTime = showtime.StartTime,
                    EndTime = showtime.EndTime,
                    BasePrice = showtime.BasePrice,
                    Status = showtime.Status,
                    
                    // Seat Stats
                    TotalSeats = showtime.TotalSeats,
                    SoldSeats = showtime.SoldSeats,
                    ReservedSeats = showtime.ReservedSeats,
                    AvailableSeats = showtime.AvailableSeats,
                    OccupancyRate = occupancyRate,
                    
                    Notes = showtime.Notes,
                    CreatedAt = showtime.CreatedAt,
                    UpdatedAt = showtime.UpdatedAt
                };

                _logger.LogInformation("✅ Found showtime: {Title} at {CinemaName}",
                    movieInfo.Title, roomInfo.CinemaName);

                return detailDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        // ===== API #12: UPDATE SHOWTIME (ADMIN) =====

        /// <summary>
        /// Cập nhật thông tin showtime (giá, thời gian, status, notes)
        /// ⚠️ Không cho phép đổi MovieId/RoomId (phải tạo mới)
        /// </summary>
        public async Task<ShowtimeDetailDto?> UpdateShowtimeAsync(int showtimeId, UpdateShowtimeDto dto)
        {
            try
            {
                _logger.LogInformation("📝 Updating showtime {ShowtimeId}", showtimeId);

                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("Showtime not found: {ShowtimeId}", showtimeId);
                    return null;
                }

                // Update StartTime (phải check conflict nếu thay đổi)
                if (dto.StartTime.HasValue && dto.StartTime.Value != showtime.StartTime)
                {
                    // Lấy thông tin movie để tính EndTime mới
                    var movieInfo = await _movieClient.GetMovieInfoAsync(showtime.MovieId);
                    if (movieInfo == null)
                    {
                        _logger.LogWarning("Cannot update time - movie not found: {MovieId}", showtime.MovieId);
                        return null;
                    }

                    var newStartTime = dto.StartTime.Value;
                    var newEndTime = newStartTime.AddMinutes(movieInfo.Duration + 15);

                    // Check conflict
                    var hasConflict = await _unitOfWork.Showtimes.HasConflictAsync(
                        showtime.RoomId, newStartTime, newEndTime, showtimeId);

                    if (hasConflict)
                    {
                        _logger.LogWarning("❌ Schedule conflict detected for new time: {NewStart}",
                            newStartTime);
                        return null;
                    }

                    showtime.StartTime = newStartTime;
                    showtime.EndTime = newEndTime;
                    _logger.LogInformation("⏰ Updated showtime: {Start} → {End}",
                        newStartTime.ToString("HH:mm"), newEndTime.ToString("HH:mm"));
                }

                // Update BasePrice
                if (dto.BasePrice.HasValue)
                {
                    showtime.BasePrice = dto.BasePrice.Value;
                    _logger.LogInformation("💰 Updated BasePrice: {Price}", dto.BasePrice.Value);
                }

                // Update Status
                if (!string.IsNullOrWhiteSpace(dto.Status))
                {
                    showtime.Status = dto.Status;
                    _logger.LogInformation("🏷️ Updated Status: {Status}", dto.Status);
                }

                // Update Notes
                if (dto.Notes != null)
                {
                    showtime.Notes = dto.Notes;
                }

                showtime.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Showtimes.UpdateAsync(showtime);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("✅ Showtime {ShowtimeId} updated successfully", showtimeId);

                // Return updated detail
                return await GetShowtimeByIdAsync(showtimeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        // ===== API #13: DELETE SHOWTIME (ADMIN) =====

        /// <summary>
        /// Xóa suất chiếu (chỉ nếu chưa có ghế nào được bán)
        /// </summary>
        public async Task<bool> DeleteShowtimeAsync(int showtimeId)
        {
            try
            {
                _logger.LogInformation("🗑️ Deleting showtime {ShowtimeId}", showtimeId);

                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("Showtime not found: {ShowtimeId}", showtimeId);
                    return false;
                }

                // Kiểm tra có ghế nào đã sold chưa
                var canDelete = await _unitOfWork.Showtimes.CanDeleteAsync(showtimeId);
                if (!canDelete)
                {
                    _logger.LogWarning("❌ Cannot delete showtime {ShowtimeId} - has sold seats", showtimeId);
                    return false;
                }

                await _unitOfWork.BeginTransactionAsync();

                try
                {
                    // Xóa tất cả ghế của showtime này
                    var seats = await _unitOfWork.ShowtimeSeats.GetByShowtimeIdAsync(showtimeId);
                    // EF Core sẽ cascade delete nếu được config

                    // Xóa showtime
                    await _unitOfWork.Showtimes.DeleteAsync(showtimeId);
                    await _unitOfWork.CommitTransactionAsync();

                    _logger.LogInformation("✅ Showtime {ShowtimeId} deleted successfully ({SeatCount} seats removed)",
                        showtimeId, seats.Count);

                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error deleting showtime {ShowtimeId}", showtimeId);
                    await _unitOfWork.RollbackTransactionAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error deleting showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        // ===== PLACEHOLDER METHODS (Will implement in Phase 2-5) =====

        // API #1: GET SHOWTIMES WITH FILTER & PAGINATION (PUBLIC)
        public async Task<PaginatedResultDto<ShowtimeDto>> GetShowtimesAsync(ShowtimeFilterDto filter)
        {
            try
            {
                _logger.LogInformation(
                    "📋 Getting showtimes: Movie={MovieId}, Cinema={CinemaId}, Date={Date}, Page={Page}",
                    filter.MovieId, filter.CinemaId, filter.Date, filter.PageNumber);

                // Get paginated showtimes from repository
                var (showtimes, totalCount) = await _unitOfWork.Showtimes.GetPagedAsync(
                    filter.PageNumber,
                    filter.PageSize,
                    filter.MovieId,
                    filter.CinemaId,
                    filter.RoomId,
                    filter.Date,
                    filter.FromDate,
                    filter.ToDate,
                    filter.Status,
                    filter.HasAvailableSeats);

                if (!showtimes.Any())
                {
                    _logger.LogInformation("No showtimes found with current filter");
                    return new PaginatedResultDto<ShowtimeDto>
                    {
                        Items = new List<ShowtimeDto>(),
                        TotalCount = 0,
                        Page = filter.PageNumber,
                        PageSize = filter.PageSize,
                        TotalPages = 0
                    };
                }

                // Enrich with Movie & Room info (batch to optimize)
                var movieIds = showtimes.Select(s => s.MovieId).Distinct().ToList();
                var roomIds = showtimes.Select(s => s.RoomId).Distinct().ToList();

                // Get movie infos (parallel calls)
                var movieInfoTasks = movieIds.Select(id => _movieClient.GetMovieInfoAsync(id));
                var movieInfos = await Task.WhenAll(movieInfoTasks);
                var movieDict = movieInfos.Where(m => m != null).ToDictionary(m => m!.MovieId, m => m!);

                // Get room infos (parallel calls)
                var roomInfoTasks = roomIds.Select(id => _theaterClient.GetRoomInfoAsync(id));
                var roomInfos = await Task.WhenAll(roomInfoTasks);
                var roomDict = roomInfos.Where(r => r != null).ToDictionary(r => r!.RoomId, r => r!);

                // Map to DTOs
                var showtimeDtos = showtimes.Select(s =>
                {
                    var movie = movieDict.GetValueOrDefault(s.MovieId);
                    var room = roomDict.GetValueOrDefault(s.RoomId);

                    return new ShowtimeDto
                    {
                        ShowtimeId = s.ShowtimeId,
                        MovieId = s.MovieId,
                        MovieTitle = movie?.Title ?? "Unknown Movie",
                        MoviePosterUrl = movie?.PosterUrl,
                        MovieDuration = movie?.Duration ?? 0,
                        MovieRating = movie?.Rating ?? "",
                        
                        RoomId = s.RoomId,
                        RoomName = room?.RoomName ?? "Unknown Room",
                        RoomType = room?.RoomType ?? "",
                        
                        CinemaId = s.CinemaId,
                        CinemaName = room?.CinemaName ?? "Unknown Cinema",
                        
                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        BasePrice = s.BasePrice,
                        Status = s.Status,
                        
                        TotalSeats = s.TotalSeats,
                        SoldSeats = s.SoldSeats,
                        ReservedSeats = s.ReservedSeats,
                        AvailableSeats = s.AvailableSeats,
                        
                        Notes = s.Notes,
                        CreatedAt = s.CreatedAt
                    };
                }).ToList();

                var totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);

                _logger.LogInformation("✅ Found {Count} showtimes (Total: {Total}, Page {Page}/{TotalPages})",
                    showtimeDtos.Count, totalCount, filter.PageNumber, totalPages);

                return new PaginatedResultDto<ShowtimeDto>
                {
                    Items = showtimeDtos,
                    TotalCount = totalCount,
                    Page = filter.PageNumber,
                    PageSize = filter.PageSize,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtimes");
                throw;
            }
        }

        // API #3: GET SHOWTIME SEATS (PUBLIC)
        public async Task<ShowtimeSeatsDto?> GetShowtimeSeatsAsync(int showtimeId, string? userId = null)
        {
            try
            {
                _logger.LogInformation("🪑 Getting seats for showtime {ShowtimeId}, User={UserId}", 
                    showtimeId, userId ?? "Anonymous");

                // Validate showtime exists
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("Showtime not found: {ShowtimeId}", showtimeId);
                    return null;
                }

                // Get room info
                var roomInfo = await _theaterClient.GetRoomInfoAsync(showtime.RoomId);
                if (roomInfo == null)
                {
                    _logger.LogWarning("Room info not found: {RoomId}", showtime.RoomId);
                    return null;
                }

                // Get all seats
                var seats = await _unitOfWork.ShowtimeSeats.GetByShowtimeIdAsync(showtimeId);

                // Map to DTOs
                var seatDtos = seats.Select(s => new ShowtimeSeatDto
                {
                    ShowtimeSeatId = s.ShowtimeSeatId,
                    ShowtimeId = s.ShowtimeId,
                    SeatTemplateId = s.SeatTemplateId,
                    SeatRow = s.SeatRow,
                    SeatNumber = s.SeatNumber,
                    SeatLabel = s.SeatLabel,
                    SeatType = s.SeatType,
                    SeatExtraPrice = s.SeatExtraPrice,
                    FinalPrice = s.FinalPrice,
                    Status = s.Status,
                    ReservedAt = s.ReservedAt,
                    ReservedUntil = s.ReservedUntil,
                    IsReservedByMe = !string.IsNullOrEmpty(userId) && 
                                     s.Status == "Reserved" && 
                                     s.ReservedByUserId == userId
                }).ToList();

                // Calculate seat type counts & prices
                var seatTypeCounts = seatDtos
                    .GroupBy(s => s.SeatType)
                    .ToDictionary(g => g.Key, g => g.Count());

                var seatTypePrices = seatDtos
                    .GroupBy(s => s.SeatType)
                    .ToDictionary(g => g.Key, g => g.First().FinalPrice);

                var seatsDto = new ShowtimeSeatsDto
                {
                    ShowtimeId = showtimeId,
                    RoomId = roomInfo.RoomId,
                    RoomName = roomInfo.RoomName,
                    RoomType = roomInfo.RoomType,
                    
                    TotalSeats = showtime.TotalSeats,
                    AvailableSeats = showtime.AvailableSeats,
                    ReservedSeats = showtime.ReservedSeats,
                    SoldSeats = showtime.SoldSeats,
                    
                    BasePrice = showtime.BasePrice,
                    Seats = seatDtos,
                    
                    SeatTypeCounts = seatTypeCounts,
                    SeatTypePrices = seatTypePrices
                };

                _logger.LogInformation("✅ Retrieved {Count} seats for showtime {ShowtimeId} " +
                    "({Available} available, {Reserved} reserved, {Sold} sold)",
                    seatDtos.Count, showtimeId, 
                    showtime.AvailableSeats, showtime.ReservedSeats, showtime.SoldSeats);

                return seatsDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting seats for showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        // API #4: GET SHOWTIMES BY MOVIE (GROUP BY DATE & CINEMA)
        /// <summary>
        /// Lấy suất chiếu theo phim, group theo ngày và rạp
        /// Dùng cho trang Movie Detail để hiển thị lịch chiếu
        /// </summary>
        public async Task<List<ShowtimeGroupDto>> GetShowtimesByMovieAsync(
            int movieId,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            try
            {
                _logger.LogInformation(
                    "🎬 Getting showtimes for Movie {MovieId} (From: {From}, To: {To})",
                    movieId, fromDate?.ToString("yyyy-MM-dd") ?? "today", toDate?.ToString("yyyy-MM-dd") ?? "7 days");

                // Default: từ hôm nay đến 7 ngày sau
                var from = fromDate ?? DateTime.UtcNow.Date;
                var to = toDate ?? DateTime.UtcNow.Date.AddDays(7);

                // Validate movie exists
                var movieInfo = await _movieClient.GetMovieInfoAsync(movieId);
                if (movieInfo == null)
                {
                    _logger.LogWarning("❌ Movie {MovieId} not found", movieId);
                    return new List<ShowtimeGroupDto>();
                }

                // Get all showtimes
                var showtimes = await _unitOfWork.Showtimes.GetByMovieIdAsync(movieId, from, to);

                if (!showtimes.Any())
                {
                    _logger.LogInformation("📭 No showtimes found for Movie {MovieId}", movieId);
                    return new List<ShowtimeGroupDto>();
                }

                // Get cinema info (batch)
                var cinemaIds = showtimes.Select(s => s.CinemaId).Distinct().ToList();
                var roomIds = showtimes.Select(s => s.RoomId).Distinct().ToList();

                var roomInfoTasks = roomIds.Select(id => _theaterClient.GetRoomInfoAsync(id));
                var roomInfos = await Task.WhenAll(roomInfoTasks);
                var roomDict = roomInfos.Where(r => r != null).ToDictionary(r => r!.RoomId, r => r!);

                // Group by Date first, then by Cinema
                var grouped = showtimes
                    .GroupBy(s => s.StartTime.Date)
                    .OrderBy(g => g.Key)
                    .Select(dateGroup => new ShowtimeGroupDto
                    {
                        GroupKey = dateGroup.Key.ToString("yyyy-MM-dd"),
                        GroupName = dateGroup.Key.ToString("dddd, dd/MM/yyyy"),
                        GroupDate = dateGroup.Key,
                        Showtimes = dateGroup
                            .OrderBy(s => s.CinemaId)
                            .ThenBy(s => s.StartTime)
                            .Select(s =>
                            {
                                var room = roomDict.GetValueOrDefault(s.RoomId);
                                return new ShowtimeDto
                                {
                                    ShowtimeId = s.ShowtimeId,
                                    MovieId = s.MovieId,
                                    MovieTitle = movieInfo.Title,
                                    MoviePosterUrl = movieInfo.PosterUrl,
                                    MovieDuration = movieInfo.Duration,
                                    MovieRating = movieInfo.Rating,

                                    RoomId = s.RoomId,
                                    RoomName = room?.RoomName ?? "Unknown",
                                    RoomType = room?.RoomType ?? "",

                                    CinemaId = s.CinemaId,
                                    CinemaName = room?.CinemaName ?? "Unknown Cinema",

                                    StartTime = s.StartTime,
                                    EndTime = s.EndTime,
                                    BasePrice = s.BasePrice,
                                    Status = s.Status,

                                    TotalSeats = s.TotalSeats,
                                    SoldSeats = s.SoldSeats,
                                    ReservedSeats = s.ReservedSeats,
                                    AvailableSeats = s.AvailableSeats,

                                    Notes = s.Notes,
                                    CreatedAt = s.CreatedAt
                                };
                            })
                            .ToList()
                    })
                    .ToList();

                _logger.LogInformation(
                    "✅ Found {Count} showtimes for Movie {MovieId} ({Days} days)",
                    showtimes.Count, movieId, grouped.Count);

                return grouped;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtimes for Movie {MovieId}", movieId);
                throw;
            }
        }

        // API #5: GET SHOWTIMES BY CINEMA (GROUP BY DATE & MOVIE)
        /// <summary>
        /// Lấy suất chiếu theo rạp, group theo ngày và phim
        /// Dùng cho trang Cinema Detail để hiển thị lịch chiếu
        /// </summary>
        public async Task<List<ShowtimeGroupDto>> GetShowtimesByCinemaAsync(
            int cinemaId,
            DateTime? date = null)
        {
            try
            {
                _logger.LogInformation(
                    "🏢 Getting showtimes for Cinema {CinemaId} (Date: {Date})",
                    cinemaId, date?.ToString("yyyy-MM-dd") ?? "today");

                // Default: hôm nay
                var targetDate = date ?? DateTime.UtcNow.Date;

                // Get all showtimes
                var showtimes = await _unitOfWork.Showtimes.GetByCinemaIdAsync(cinemaId, targetDate);

                if (!showtimes.Any())
                {
                    _logger.LogInformation("📭 No showtimes found for Cinema {CinemaId}", cinemaId);
                    return new List<ShowtimeGroupDto>();
                }

                // Get movie & room info (batch)
                var movieIds = showtimes.Select(s => s.MovieId).Distinct().ToList();
                var roomIds = showtimes.Select(s => s.RoomId).Distinct().ToList();

                var movieInfoTasks = movieIds.Select(id => _movieClient.GetMovieInfoAsync(id));
                var movieInfos = await Task.WhenAll(movieInfoTasks);
                var movieDict = movieInfos.Where(m => m != null).ToDictionary(m => m!.MovieId, m => m!);

                var roomInfoTasks = roomIds.Select(id => _theaterClient.GetRoomInfoAsync(id));
                var roomInfos = await Task.WhenAll(roomInfoTasks);
                var roomDict = roomInfos.Where(r => r != null).ToDictionary(r => r!.RoomId, r => r!);

                // Group by Movie
                var grouped = showtimes
                    .GroupBy(s => s.MovieId)
                    .Select(movieGroup =>
                    {
                        var movie = movieDict.GetValueOrDefault(movieGroup.Key);
                        return new ShowtimeGroupDto
                        {
                            GroupKey = $"movie-{movieGroup.Key}",
                            GroupName = movie?.Title ?? $"Movie {movieGroup.Key}",
                            GroupDate = targetDate,
                            Showtimes = movieGroup
                                .OrderBy(s => s.StartTime)
                                .Select(s =>
                                {
                                    var room = roomDict.GetValueOrDefault(s.RoomId);
                                    return new ShowtimeDto
                                    {
                                        ShowtimeId = s.ShowtimeId,
                                        MovieId = s.MovieId,
                                        MovieTitle = movie?.Title ?? "Unknown",
                                        MoviePosterUrl = movie?.PosterUrl,
                                        MovieDuration = movie?.Duration ?? 0,
                                        MovieRating = movie?.Rating ?? "",

                                        RoomId = s.RoomId,
                                        RoomName = room?.RoomName ?? "Unknown",
                                        RoomType = room?.RoomType ?? "",

                                        CinemaId = s.CinemaId,
                                        CinemaName = room?.CinemaName ?? "Unknown Cinema",

                                        StartTime = s.StartTime,
                                        EndTime = s.EndTime,
                                        BasePrice = s.BasePrice,
                                        Status = s.Status,

                                        TotalSeats = s.TotalSeats,
                                        SoldSeats = s.SoldSeats,
                                        ReservedSeats = s.ReservedSeats,
                                        AvailableSeats = s.AvailableSeats,

                                        Notes = s.Notes,
                                        CreatedAt = s.CreatedAt
                                    };
                                })
                                .ToList()
                        };
                    })
                    .OrderBy(g => g.GroupName)
                    .ToList();

                _logger.LogInformation(
                    "✅ Found {Count} showtimes for Cinema {CinemaId} ({Movies} movies)",
                    showtimes.Count, cinemaId, grouped.Count);

                return grouped;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtimes for Cinema {CinemaId}", cinemaId);
                throw;
            }
        }

        /// <summary>
        /// API #6: RESERVE SEATS (PUBLIC - CUSTOMER)
        /// ✅ NEW FLOW: Check conflicts → Validate max 5 showtimes → Reserve
        /// </summary>
        public async Task<ReservationDto?> ReserveSeatsAsync(
            int showtimeId, 
            ReserveSeatsDto dto, 
            string userId)
        {
            try
            {
                _logger.LogInformation(
                    "🔒 User {UserId} reserving {Count} seats in Showtime {ShowtimeId}",
                    userId, dto.SeatIds.Count, showtimeId);

                // ===== VALIDATION 1: Giới hạn 5 ghế per showtime =====
                if (dto.SeatIds.Count > 5)
                {
                    _logger.LogWarning(
                        "❌ User {UserId} tried to reserve {Count} seats (max 5)",
                        userId, dto.SeatIds.Count);
                    throw new InvalidOperationException(
                        "Bạn chỉ có thể đặt tối đa 5 ghế cho mỗi suất chiếu");
                }

                // ===== VALIDATION 2: Showtime exists & active =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    throw new KeyNotFoundException($"Suất chiếu {showtimeId} không tồn tại");
                }

                if (showtime.Status != "Active")
                {
                    _logger.LogWarning(
                        "❌ Showtime {ShowtimeId} is not active (Status: {Status})",
                        showtimeId, showtime.Status);
                    throw new InvalidOperationException(
                        $"Suất chiếu không khả dụng (Trạng thái: {showtime.Status})");
                }

                // ===== VALIDATION 3: Showtime chưa bắt đầu (>10 phút) =====
                if (showtime.StartTime <= DateTime.UtcNow.AddMinutes(10))
                {
                    _logger.LogWarning(
                        "❌ Showtime {ShowtimeId} starts too soon (less than 10 min)",
                        showtimeId);
                    throw new InvalidOperationException(
                        "Suất chiếu sắp bắt đầu. Vui lòng chọn suất khác.");
                }

                // ===== VALIDATION 4: Check user active reservations (CONFLICT CHECK) =====
                var allUserReservations = await _unitOfWork.ShowtimeSeats
                    .GetAllActiveReservationsByUserAsync(userId);

                if (allUserReservations.Any())
                {
                    _logger.LogInformation(
                        "📊 User {UserId} has {Count} active reserved seats",
                        userId, allUserReservations.Count);

                    // Group by ShowtimeId
                    var reservationsByShowtime = allUserReservations
                        .GroupBy(s => s.ShowtimeId)
                        .Select(g => new {
                            ShowtimeId = g.Key,
                            Showtime = g.First().Showtime,
                            Seats = g.ToList()
                        })
                        .ToList();

                    _logger.LogInformation(
                        "📊 Grouped into {Count} showtime(s)",
                        reservationsByShowtime.Count);

                    // ===== CHECK 4A: Conflict - User has reservation in OTHER showtimes =====
                    var otherReservations = reservationsByShowtime
                        .Where(r => r.ShowtimeId != showtimeId)
                        .ToList();

                    if (otherReservations.Any())
                    {
                        _logger.LogWarning(
                            "❌ CONFLICT: User {UserId} has reservations in {Count} other showtime(s). " +
                            "Showtimes: [{Showtimes}]",
                            userId, 
                            otherReservations.Count,
                            string.Join(", ", otherReservations.Select(r => r.ShowtimeId)));

                        // Build conflict info
                        var conflictSummaries = new List<UserReservationSummaryDto>();

                        foreach (var res in otherReservations)
                        {
                            var firstSeat = res.Seats.First();
                            var movieInfo = await _movieClient.GetMovieInfoAsync(res.Showtime.MovieId);
                            var roomInfo = await _theaterClient.GetRoomInfoAsync(res.Showtime.RoomId);

                            conflictSummaries.Add(new UserReservationSummaryDto
                            {
                                ShowtimeId = res.ShowtimeId,
                                MovieTitle = movieInfo?.Title ?? "Unknown Movie",
                                CinemaName = roomInfo?.CinemaName ?? "Unknown Cinema",
                                RoomName = roomInfo?.RoomName ?? "Unknown Room",
                                ShowDate = res.Showtime.StartTime,
                                ReservedSeatsCount = res.Seats.Count,
                                SeatLabels = res.Seats.Select(s => s.SeatLabel).OrderBy(l => l).ToList(),
                                TotalPrice = res.Seats.Sum(s => s.FinalPrice),
                                ReservedAt = firstSeat.ReservedAt!.Value,
                                ReservedUntil = firstSeat.ReservedUntil!.Value,
                                RemainingSeconds = (int)(firstSeat.ReservedUntil!.Value - DateTime.UtcNow).TotalSeconds
                            });
                        }

                        // Throw conflict exception
                        throw new ReservationConflictException(
                            $"Bạn đang giữ ghế ở {otherReservations.Count} suất chiếu khác. " +
                            "Vui lòng hoàn tất thanh toán hoặc hủy để tiếp tục.",
                            conflictSummaries);
                    }

                    // ===== CHECK 4B: Max 5 showtimes limit (including current) =====
                    // Note: Sau khi reserve, user sẽ có reservation ở showtime này
                    var currentShowtimeCount = reservationsByShowtime.Count;
                    var willHaveShowtimeCount = reservationsByShowtime.Any(r => r.ShowtimeId == showtimeId)
                        ? currentShowtimeCount
                        : currentShowtimeCount + 1;

                    if (willHaveShowtimeCount > 5)
                    {
                        _logger.LogWarning(
                            "❌ User {UserId} would exceed max limit: " +
                            "Current: {Current}, After reserve: {After}",
                            userId, currentShowtimeCount, willHaveShowtimeCount);

                        throw new InvalidOperationException(
                            $"Bạn đã đạt giới hạn tối đa 5 suất chiếu " +
                            $"(hiện tại: {currentShowtimeCount}). " +
                            "Vui lòng hoàn tất hoặc hủy trước khi đặt thêm.");
                    }

                    // ===== CHECK 4C: Already have reservation in THIS showtime =====
                    var currentShowtimeReservation = reservationsByShowtime
                        .FirstOrDefault(r => r.ShowtimeId == showtimeId);

                    if (currentShowtimeReservation != null)
                    {
                        _logger.LogWarning(
                            "❌ User {UserId} already has {Count} reserved seats in this showtime. " +
                            "Must release first.",
                            userId, currentShowtimeReservation.Seats.Count);

                        throw new InvalidOperationException(
                            $"Bạn đã giữ {currentShowtimeReservation.Seats.Count} ghế trong suất chiếu này. " +
                            "Vui lòng hủy trước nếu muốn chọn ghế khác.");
                    }
                }

                // ===== STEP 1: Reserve ghế qua SeatService =====
                _logger.LogInformation("✅ All validations passed. Proceeding with reservation...");

                var reserveSuccess = await _seatService.ReserveSeatsAsync(
                    showtimeId,
                    dto.SeatIds,
                    userId,
                    dto.ReservationMinutes);

                if (!reserveSuccess)
                {
                    _logger.LogWarning("❌ Failed to reserve seats for User {UserId}", userId);
                    throw new InvalidOperationException(
                        "Không thể giữ ghế. Vui lòng thử lại.");
                }

                // ===== STEP 2: Lấy thông tin ghế đã reserve =====
                var reservedSeats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(dto.SeatIds);

                var reservedSeatDtos = reservedSeats.Select(s => new ShowtimeSeatDto
                {
                    ShowtimeSeatId = s.ShowtimeSeatId,
                    ShowtimeId = s.ShowtimeId,
                    SeatTemplateId = s.SeatTemplateId,
                    SeatRow = s.SeatRow,
                    SeatNumber = s.SeatNumber,
                    SeatLabel = s.SeatLabel,
                    SeatType = s.SeatType,
                    SeatExtraPrice = s.SeatExtraPrice,
                    FinalPrice = s.FinalPrice,
                    Status = s.Status,
                    ReservedAt = s.ReservedAt,
                    ReservedUntil = s.ReservedUntil,
                    IsReservedByMe = true
                }).ToList();

                var totalPrice = reservedSeatDtos.Sum(s => s.FinalPrice);
                var reservedAt = reservedSeats.First().ReservedAt!.Value;
                var reservedUntil = reservedSeats.First().ReservedUntil!.Value;
                var remainingSeconds = (int)(reservedUntil - DateTime.UtcNow).TotalSeconds;

                var reservationDto = new ReservationDto
                {
                    ShowtimeId = showtimeId,
                    ReservedSeats = reservedSeatDtos,
                    TotalPrice = totalPrice,
                    ReservedAt = reservedAt,
                    ReservedUntil = reservedUntil,
                    RemainingSeconds = remainingSeconds
                };

                _logger.LogInformation(
                    "✅ User {UserId} successfully reserved {Count} seats " +
                    "(Total: {Total}₫, Valid until: {Until})",
                    userId, dto.SeatIds.Count, totalPrice, reservedUntil.ToString("HH:mm:ss"));

                return reservationDto;
            }
            catch (ReservationConflictException)
            {
                // Re-throw conflict exception để controller handle
                throw;
            }
            catch (InvalidOperationException)
            {
                // Re-throw validation exceptions
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "❌ Error reserving seats for User {UserId} in Showtime {ShowtimeId}",
                    userId, showtimeId);
                throw;
            }
        }

        // API #7: RELEASE SEATS (PUBLIC - CUSTOMER)
        /// <summary>
        /// Hủy giữ ghế (nếu không thanh toán)
        /// ✅ Chỉ user giữ ghế mới được release
        /// ✅ Transaction-safe
        /// </summary>
        public async Task<bool> ReleaseSeatsAsync(int showtimeId, ReleaseSeatsDto dto, string userId)
        {
            try
            {
                _logger.LogInformation(
                    "🔓 User {UserId} releasing {Count} seats in Showtime {ShowtimeId}",
                    userId, dto.SeatIds.Count, showtimeId);

                // ===== VALIDATION: Showtime exists =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return false;
                }

                // ===== STEP 1: Get seat details BEFORE releasing =====
                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(dto.SeatIds);
                var seatsToRelease = seats.Where(s => 
                    s.ShowtimeId == showtimeId && 
                    s.Status == "Reserved" && 
                    s.ReservedByUserId == userId).ToList();

                if (!seatsToRelease.Any())
                {
                    _logger.LogWarning(
                        "❌ No valid seats to release for User {UserId} (seats may not belong to this user or not reserved)",
                        userId);
                    return false;
                }

                // ✅ STORE seat info for event (before release clears it)
                var seatLabels = seatsToRelease
                    .Select(s => s.SeatLabel)
                    .OrderBy(l => l)
                    .ToList();

                // ===== STEP 2: Release seats qua SeatService =====
                var releaseSuccess = await _seatService.ReleaseSeatsAsync(
                    showtimeId,
                    dto.SeatIds,
                    userId);

                if (!releaseSuccess)
                {
                    _logger.LogWarning(
                        "❌ Failed to release seats for User {UserId}",
                        userId);
                    return false;
                }

                _logger.LogInformation(
                    "✅ User {UserId} successfully released {Count} seats in Showtime {ShowtimeId}",
                    userId, seatsToRelease.Count, showtimeId);

                // ===== STEP 3: GET SHOWTIME INFO FOR EVENT =====
                var movieInfo = await _movieClient.GetMovieInfoAsync(showtime.MovieId);
                var roomInfo = await _theaterClient.GetRoomInfoAsync(showtime.RoomId);

                // ===== STEP 4: PUBLISH SeatsReleasedEvent → BookingService =====
                try
                {
                    var seatsReleasedEvent = new SeatsReleasedEvent
                    {
                        ShowtimeId = showtimeId,
                        MovieId = showtime.MovieId,
                        MovieTitle = movieInfo?.Title ?? "Unknown Movie",
                        CinemaId = showtime.CinemaId,
                        CinemaName = roomInfo?.CinemaName ?? "Unknown Cinema",
                        RoomId = showtime.RoomId,
                        RoomName = roomInfo?.RoomName ?? "Unknown Room",
                        ShowDate = showtime.StartTime,

                        UserId = userId,
                        UserEmail = "",  // Không có email ở context này

                        SeatIds = dto.SeatIds,
                        SeatLabels = seatLabels,
                        ReleasedSeatsCount = seatsToRelease.Count,

                        ReleasedAt = DateTime.UtcNow,
                        Reason = "User released seats",
                        CorrelationId = Guid.NewGuid().ToString()
                    };

                    await _messagePublisher.PublishAsync(
                        seatsReleasedEvent,
                        "seats.released",  // Routing key
                        seatsReleasedEvent.CorrelationId);

                    _logger.LogInformation(
                        "📤 Published SeatsReleasedEvent: Showtime={ShowtimeId}, User={UserId}, Seats=[{Seats}], CorrelationId={CorrelationId}",
                        showtimeId, userId, string.Join(", ", seatLabels), seatsReleasedEvent.CorrelationId);
                }
                catch (Exception eventEx)
                {
                    // ⚠️ Event publish failed, but seats are already released
                    // Don't rollback - log error for monitoring
                    _logger.LogError(eventEx,
                        "❌ Failed to publish SeatsReleasedEvent, but seats were released. " +
                        "BookingService may not auto-cancel booking! Manual intervention needed. " +
                        "ShowtimeId={ShowtimeId}, UserId={UserId}",
                        showtimeId, userId);

                    // Still return true because seats were released successfully
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error releasing seats for User {UserId} in Showtime {ShowtimeId}",
                    userId, showtimeId);
                throw;
            }
        }

        // ===== API #8: GET SHOWTIME STATISTICS (STAFF) =====

        /// <summary>
        /// Thống kê tổng quan suất chiếu theo khoảng thời gian
        /// ✅ Tổng số suất chiếu (Active/Cancelled/Finished)
        /// ✅ Tổng số ghế (Available/Reserved/Sold)
        /// ✅ Tổng doanh thu
        /// ✅ Tỷ lệ lấp đầy trung bình
        /// ✅ Giá vé trung bình
        /// </summary>
        public async Task<ShowtimeStatisticsDto> GetShowtimeStatisticsAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                _logger.LogInformation(
                    "📈 Getting showtime statistics from {FromDate} to {ToDate}",
                    fromDate.ToString("yyyy-MM-dd"), toDate.ToString("yyyy-MM-dd"));

                // ===== STEP 1: VALIDATE DATE RANGE =====
                if (fromDate > toDate)
                {
                    _logger.LogWarning("❌ Invalid date range: fromDate > toDate");
                    throw new ArgumentException("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc");
                }

                // Limit to max 90 days
                var daysDiff = (toDate - fromDate).TotalDays;
                if (daysDiff > 90)
                {
                    _logger.LogWarning("⚠️ Date range exceeds 90 days, limiting to 90 days");
                    toDate = fromDate.AddDays(90);
                }

                // ===== STEP 2: QUERY SHOWTIMES =====
                var showtimes = await _unitOfWork.Showtimes.GetByRoomIdAsync(
                    roomId: 0, // Hack: pass 0 để lấy tất cả
                    fromDate: fromDate,
                    toDate: toDate);

                // Actually, use better query
                var showtimesQuery = await _context.Showtimes
                    .Where(s => s.StartTime >= fromDate && s.StartTime <= toDate)
                    .ToListAsync();

                if (!showtimesQuery.Any())
                {
                    _logger.LogInformation("📭 No showtimes found in the specified period");
                    return new ShowtimeStatisticsDto
                    {
                        FromDate = fromDate,
                        ToDate = toDate,
                        TotalShowtimes = 0,
                        ActiveShowtimes = 0,
                        FinishedShowtimes = 0,
                        CancelledShowtimes = 0,
                        TotalSeatsAvailable = 0,
                        TotalSeatsSold = 0,
                        TotalSeatsReserved = 0,
                        TotalRevenue = 0,
                        AverageOccupancyRate = 0,
                        AverageTicketPrice = 0
                    };
                }

                // ===== STEP 3: COUNT BY STATUS =====
                var totalShowtimes = showtimesQuery.Count;
                var activeShowtimes = showtimesQuery.Count(s => s.Status == "Active");
                var finishedShowtimes = showtimesQuery.Count(s => s.Status == "Finished");
                var cancelledShowtimes = showtimesQuery.Count(s => s.Status == "Cancelled");

                // ===== STEP 4: SUM SEATS =====
                var totalSeatsAvailable = showtimesQuery.Sum(s => s.AvailableSeats);
                var totalSeatsReserved = showtimesQuery.Sum(s => s.ReservedSeats);
                var totalSeatsSold = showtimesQuery.Sum(s => s.SoldSeats);
                var totalSeatsCapacity = showtimesQuery.Sum(s => s.TotalSeats);

                // ===== STEP 5: CALCULATE REVENUE =====
                // Revenue = Tổng giá của tất cả ghế đã sold
                var showtimeIds = showtimesQuery.Select(s => s.ShowtimeId).ToList();

                var soldSeats = await _context.ShowtimeSeats
                    .Where(ss => showtimeIds.Contains(ss.ShowtimeId) && ss.Status == "Sold")
                    .ToListAsync();

                var totalRevenue = soldSeats.Sum(ss => ss.FinalPrice);

                // ===== STEP 6: CALCULATE AVERAGES =====

                // Average occupancy rate
                var averageOccupancyRate = totalSeatsCapacity > 0
                    ? Math.Round((decimal)totalSeatsSold / totalSeatsCapacity * 100, 2)
                    : 0;

                // Average ticket price
                var averageTicketPrice = totalSeatsSold > 0
                    ? Math.Round(totalRevenue / totalSeatsSold, 2)
                    : 0;

                // ===== STEP 7: BUILD RESPONSE =====
                var statistics = new ShowtimeStatisticsDto
                {
                    TotalShowtimes = totalShowtimes,
                    ActiveShowtimes = activeShowtimes,
                    FinishedShowtimes = finishedShowtimes,
                    CancelledShowtimes = cancelledShowtimes,

                    TotalSeatsAvailable = totalSeatsAvailable,
                    TotalSeatsSold = totalSeatsSold,
                    TotalSeatsReserved = totalSeatsReserved,

                    TotalRevenue = totalRevenue,
                    AverageOccupancyRate = averageOccupancyRate,
                    AverageTicketPrice = averageTicketPrice,

                    FromDate = fromDate,
                    ToDate = toDate
                };

                _logger.LogInformation(
                    "✅ Statistics: {Total} showtimes, {Sold} seats sold, {Revenue}đ revenue, {OccupancyRate}% occupancy",
                    totalShowtimes, totalSeatsSold, totalRevenue, averageOccupancyRate);

                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtime statistics");
                throw;
            }
        }

        // ===== API #9: GET OCCUPANCY RATES (STAFF) =====

        /// <summary>
        /// Lấy tỷ lệ lấp đầy suất chiếu theo cinema/ngày
        /// ✅ Dùng để Staff xem suất nào đông/vắng
        /// ✅ Hỗ trợ quyết định điều chỉnh giá, marketing
        /// </summary>
        public async Task<List<OccupancyDto>> GetOccupancyRatesAsync(int? cinemaId = null, DateTime? date = null)
        {
            try
            {
                _logger.LogInformation(
                    "📊 Getting occupancy rates (Cinema: {CinemaId}, Date: {Date})",
                    cinemaId?.ToString() ?? "All", date?.ToString("yyyy-MM-dd") ?? "Today");

                // Default: hôm nay
                var targetDate = date ?? DateTime.UtcNow.Date;
                var nextDay = targetDate.AddDays(1);

                // ===== STEP 1: QUERY SHOWTIMES =====
                var query = _context.Showtimes
                    .Where(s => s.StartTime >= targetDate &&
                               s.StartTime < nextDay &&
                               s.Status != "Cancelled");

                // Filter by cinema nếu có
                if (cinemaId.HasValue)
                {
                    query = query.Where(s => s.CinemaId == cinemaId.Value);
                }

                var showtimes = await query
                    .OrderBy(s => s.StartTime)
                    .ToListAsync();

                if (!showtimes.Any())
                {
                    _logger.LogInformation("📭 No showtimes found for the specified criteria");
                    return new List<OccupancyDto>();
                }

                // ===== STEP 2: GET MOVIE & ROOM INFO (BATCH) =====
                var movieIds = showtimes.Select(s => s.MovieId).Distinct().ToList();
                var roomIds = showtimes.Select(s => s.RoomId).Distinct().ToList();

                // Parallel calls
                var movieInfoTasks = movieIds.Select(id => _movieClient.GetMovieInfoAsync(id));
                var movieInfos = await Task.WhenAll(movieInfoTasks);
                var movieDict = movieInfos.Where(m => m != null).ToDictionary(m => m!.MovieId, m => m!);

                var roomInfoTasks = roomIds.Select(id => _theaterClient.GetRoomInfoAsync(id));
                var roomInfos = await Task.WhenAll(roomInfoTasks);
                var roomDict = roomInfos.Where(r => r != null).ToDictionary(r => r!.RoomId, r => r!);

                // ===== STEP 3: CALCULATE OCCUPANCY =====
                var occupancyList = showtimes.Select(s =>
                {
                    var movie = movieDict.GetValueOrDefault(s.MovieId);
                    var room = roomDict.GetValueOrDefault(s.RoomId);

                    // Calculate occupancy rate
                    var occupancyRate = s.TotalSeats > 0
                        ? Math.Round((decimal)s.SoldSeats / s.TotalSeats * 100, 2)
                        : 0;

                    // Determine occupancy level
                    string occupancyLevel;
                    if (occupancyRate >= 100)
                        occupancyLevel = "Full";
                    else if (occupancyRate >= 70)
                        occupancyLevel = "High";
                    else if (occupancyRate >= 40)
                        occupancyLevel = "Medium";
                    else
                        occupancyLevel = "Low";

                    return new OccupancyDto
                    {
                        ShowtimeId = s.ShowtimeId,
                        MovieTitle = movie?.Title ?? "Unknown Movie",
                        RoomName = room?.RoomName ?? "Unknown Room",
                        StartTime = s.StartTime,

                        TotalSeats = s.TotalSeats,
                        SoldSeats = s.SoldSeats,
                        ReservedSeats = s.ReservedSeats,
                        AvailableSeats = s.AvailableSeats,

                        OccupancyRate = occupancyRate,
                        OccupancyLevel = occupancyLevel
                    };
                }).ToList();

                _logger.LogInformation(
                    "✅ Found {Count} showtimes (Avg occupancy: {AvgRate}%)",
                    occupancyList.Count,
                    occupancyList.Any() ? Math.Round(occupancyList.Average(o => o.OccupancyRate), 2) : 0);

                return occupancyList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting occupancy rates");
                throw;
            }
        }

        // ===== API #10: UPDATE SHOWTIME STATUS (STAFF/ADMIN) =====

        /// <summary>
        /// Cập nhật trạng thái suất chiếu
        /// ✅ Active → Cancelled (Staff cần lý do)
        /// ✅ Active → Finished (Tự động hoặc thủ công)
        /// ✅ Cancelled → Active (Mở lại suất chiếu)
        /// ❌ Không cho phép thay đổi nếu đã có ghế sold
        /// </summary>
        public async Task<ShowtimeDto?> UpdateShowtimeStatusAsync(int showtimeId, UpdateShowtimeStatusDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🏷️ Updating status for Showtime {ShowtimeId}: {OldStatus} → {NewStatus}",
                    showtimeId, "?", dto.Status);

                // ===== STEP 1: VALIDATE SHOWTIME EXISTS =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return null;
                }

                var oldStatus = showtime.Status;

                // ===== STEP 2: VALIDATE STATUS CHANGE =====

                // Nếu status không thay đổi
                if (showtime.Status == dto.Status)
                {
                    _logger.LogInformation("ℹ️ Showtime {ShowtimeId} already has status {Status}",
                        showtimeId, dto.Status);
                    return await MapToShowtimeDto(showtime);
                }

                // ===== STEP 3: BUSINESS RULES =====

                // Rule 1: Không cho phép Cancel nếu đã có ghế sold
                if (dto.Status == "Cancelled" && showtime.SoldSeats > 0)
                {
                    _logger.LogWarning(
                        "❌ Cannot cancel Showtime {ShowtimeId}: Has {SoldSeats} sold seats. Must refund first.",
                        showtimeId, showtime.SoldSeats);
                    return null;
                }

                // Rule 2: Bắt buộc lý do khi Cancel
                if (dto.Status == "Cancelled" && string.IsNullOrWhiteSpace(dto.Reason))
                {
                    _logger.LogWarning("❌ Reason is required when cancelling showtime");
                    return null;
                }

                // Rule 3: Chỉ cho phép Finished nếu showtime đã qua thời gian kết thúc
                if (dto.Status == "Finished" && showtime.EndTime > DateTime.UtcNow)
                {
                    _logger.LogWarning(
                        "❌ Cannot mark Showtime {ShowtimeId} as Finished: Still ongoing (Ends at {EndTime})",
                        showtimeId, showtime.EndTime);
                    return null;
                }

                // Rule 4: Không cho phép Active nếu đã Finished
                if (dto.Status == "Active" && oldStatus == "Finished")
                {
                    _logger.LogWarning(
                        "❌ Cannot reactivate Showtime {ShowtimeId}: Already finished",
                        showtimeId);
                    return null;
                }

                // ===== STEP 4: UPDATE STATUS =====
                showtime.Status = dto.Status;
                showtime.UpdatedAt = DateTime.UtcNow;

                // Append reason to Notes if provided
                if (!string.IsNullOrWhiteSpace(dto.Reason))
                {
                    var reasonNote = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm}] Status changed to {dto.Status}: {dto.Reason}";
                    showtime.Notes = string.IsNullOrEmpty(showtime.Notes)
                        ? reasonNote
                        : $"{showtime.Notes}\n{reasonNote}";
                }

                await _unitOfWork.Showtimes.UpdateAsync(showtime);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Successfully updated Showtime {ShowtimeId} status: {OldStatus} → {NewStatus}",
                    showtimeId, oldStatus, dto.Status);

                // ===== STEP 5: SPECIAL ACTIONS =====

                // Nếu Cancel → Release tất cả reserved seats
                if (dto.Status == "Cancelled")
                {
                    var reservedSeats = await _unitOfWork.ShowtimeSeats.GetReservedSeatsAsync(showtimeId);
                    if (reservedSeats.Any())
                    {
                        _logger.LogInformation(
                            "🔓 Releasing {Count} reserved seats due to showtime cancellation",
                            reservedSeats.Count);

                        foreach (var seat in reservedSeats)
                        {
                            seat.Status = "Available";
                            seat.ReservedAt = null;
                            seat.ReservedUntil = null;
                            seat.ReservedByUserId = null;
                            seat.UpdatedAt = DateTime.UtcNow;
                        }

                        await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(reservedSeats);
                        showtime.ReservedSeats = 0;
                        showtime.AvailableSeats += reservedSeats.Count;
                        await _unitOfWork.Showtimes.UpdateAsync(showtime);
                        await _unitOfWork.SaveChangesAsync();
                    }
                }

                // ===== STEP 6: RETURN DTO =====
                return await MapToShowtimeDto(showtime);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating status for Showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        // ===== API #14: BULK CREATE SHOWTIMES (ADMIN) =====

        /// <summary>
        /// Tạo nhiều suất chiếu cùng lúc (tiết kiệm thời gian khi lập lịch)
        /// ✅ Tự động kiểm tra conflicts cho từng suất
        /// ✅ Rollback toàn bộ nếu có 1 suất bị lỗi
        /// ✅ Tự động generate seats cho tất cả
        /// </summary>
        public async Task<List<ShowtimeDto>> BulkCreateShowtimesAsync(BulkCreateShowtimeDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "📦 Bulk creating {Count} showtimes: Movie {MovieId}, Room {RoomId}",
                    dto.StartTimes.Count, dto.MovieId, dto.RoomId);

                // ===== STEP 1: VALIDATE MOVIE =====
                _logger.LogInformation("🔌 Step 1: Validating movie {MovieId}", dto.MovieId);

                var movieInfo = await _movieClient.GetMovieInfoAsync(dto.MovieId);
                if (movieInfo == null)
                {
                    _logger.LogWarning("❌ Movie not found: {MovieId}", dto.MovieId);
                    return new List<ShowtimeDto>();
                }

                var isMovieValid = await _movieClient.ValidateMovieAsync(dto.MovieId);
                if (!isMovieValid)
                {
                    _logger.LogWarning("❌ Movie is not active: {MovieId}", dto.MovieId);
                    return new List<ShowtimeDto>();
                }

                _logger.LogInformation("✅ Movie validated: {Title} ({Duration}min)",
                    movieInfo.Title, movieInfo.Duration);

                // ===== STEP 2: VALIDATE ROOM =====
                _logger.LogInformation("🔌 Step 2: Validating room {RoomId}", dto.RoomId);

                var roomInfo = await _theaterClient.GetRoomInfoAsync(dto.RoomId);
                if (roomInfo == null)
                {
                    _logger.LogWarning("❌ Room not found: {RoomId}", dto.RoomId);
                    return new List<ShowtimeDto>();
                }

                if (!roomInfo.IsActive)
                {
                    _logger.LogWarning("❌ Room is not active: {RoomId}", dto.RoomId);
                    return new List<ShowtimeDto>();
                }

                _logger.LogInformation("✅ Room validated: {RoomName} ({TotalSeats} seats)",
                    roomInfo.RoomName, roomInfo.TotalSeats);

                // ===== STEP 3: CALCULATE END TIMES & CHECK CONFLICTS =====
                _logger.LogInformation("🔌 Step 3: Checking schedule conflicts for {Count} showtimes",
                    dto.StartTimes.Count);

                var showtimeRequests = new List<(DateTime startTime, DateTime endTime)>();

                foreach (var startTime in dto.StartTimes.OrderBy(t => t))
                {
                    var endTime = startTime.AddMinutes(movieInfo.Duration + 15); // +15 phút dọn dẹp
                    showtimeRequests.Add((startTime, endTime));

                    // Kiểm tra conflict với DB
                    var dbConflicts = await _unitOfWork.Showtimes.GetConflictingShowtimesAsync(
                        dto.RoomId, startTime, endTime);

                    if (dbConflicts.Any())
                    {
                        _logger.LogWarning(
                            "❌ Schedule conflict detected at {StartTime} with existing Showtime {ShowtimeId}",
                            startTime, dbConflicts.First().ShowtimeId);

                        return new List<ShowtimeDto>();
                    }
                }

                // Kiểm tra conflict giữa các showtimes trong bulk request
                for (int i = 0; i < showtimeRequests.Count - 1; i++)
                {
                    var current = showtimeRequests[i];
                    var next = showtimeRequests[i + 1];

                    // Check overlap: (start1 < end2) AND (end1 > start2)
                    if (current.startTime < next.endTime && current.endTime > next.startTime)
                    {
                        _logger.LogWarning(
                            "❌ Internal conflict between {StartTime1} and {StartTime2}",
                            current.startTime, next.startTime);

                        return new List<ShowtimeDto>();
                    }
                }

                _logger.LogInformation("✅ No conflicts detected");

                // ===== STEP 4: CREATE SHOWTIMES IN TRANSACTION =====
                await _unitOfWork.BeginTransactionAsync();

                try
                {
                    var createdShowtimes = new List<Showtime>();

                    foreach (var (startTime, endTime) in showtimeRequests)
                    {
                        _logger.LogInformation("📝 Creating showtime: {StartTime} → {EndTime}",
                            startTime.ToString("yyyy-MM-dd HH:mm"), endTime.ToString("HH:mm"));

                        var showtime = new Showtime
                        {
                            MovieId = dto.MovieId,
                            RoomId = dto.RoomId,
                            CinemaId = roomInfo.CinemaId,
                            StartTime = startTime,
                            EndTime = endTime,
                            BasePrice = dto.BasePrice,
                            Status = "Active",
                            TotalSeats = roomInfo.TotalSeats,
                            AvailableSeats = roomInfo.TotalSeats,
                            SoldSeats = 0,
                            ReservedSeats = 0,
                            Notes = dto.Notes,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };

                        var created = await _unitOfWork.Showtimes.CreateAsync(showtime);
                        await _unitOfWork.SaveChangesAsync();

                        createdShowtimes.Add(created);

                        // Generate seats cho showtime này
                        var seatsGenerated = await _seatService.GenerateSeatsForShowtimeAsync(
                            created.ShowtimeId,
                            dto.RoomId,
                            dto.BasePrice);

                        if (!seatsGenerated)
                        {
                            _logger.LogError("❌ Failed to generate seats for Showtime {ShowtimeId}",
                                created.ShowtimeId);
                            await _unitOfWork.RollbackTransactionAsync();
                            return new List<ShowtimeDto>();
                        }
                    }

                    await _unitOfWork.CommitTransactionAsync();

                    _logger.LogInformation(
                        "✅ Successfully bulk created {Count} showtimes with seats",
                        createdShowtimes.Count);

                    // ===== STEP 5: BUILD RESPONSE DTOs =====
                    var showtimeDtos = createdShowtimes.Select(s => new ShowtimeDto
                    {
                        ShowtimeId = s.ShowtimeId,
                        MovieId = s.MovieId,
                        MovieTitle = movieInfo.Title,
                        MoviePosterUrl = movieInfo.PosterUrl,
                        MovieDuration = movieInfo.Duration,
                        MovieRating = movieInfo.Rating,

                        RoomId = s.RoomId,
                        RoomName = roomInfo.RoomName,
                        RoomType = roomInfo.RoomType,

                        CinemaId = s.CinemaId,
                        CinemaName = roomInfo.CinemaName,

                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        BasePrice = s.BasePrice,
                        Status = s.Status,

                        TotalSeats = s.TotalSeats,
                        SoldSeats = s.SoldSeats,
                        ReservedSeats = s.ReservedSeats,
                        AvailableSeats = s.AvailableSeats,

                        Notes = s.Notes,
                        CreatedAt = s.CreatedAt
                    }).ToList();

                    return showtimeDtos;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error during bulk create, rolling back");
                    await _unitOfWork.RollbackTransactionAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error in bulk create showtimes");
                throw;
            }
        }

        // ===== API #15: CHECK SCHEDULE CONFLICTS (ADMIN) =====

        /// <summary>
        /// Kiểm tra xung đột lịch chiếu trong 1 phòng
        /// ✅ Trả về danh sách các suất chiếu bị xung đột
        /// ✅ Admin dùng để xem lịch trống trước khi tạo showtime
        /// </summary>
        public async Task<List<ShowtimeDto>> CheckScheduleConflictsAsync(
            int roomId,
            DateTime fromTime,
            DateTime toTime)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 Checking schedule conflicts for Room {RoomId}: {FromTime} → {ToTime}",
                    roomId, fromTime.ToString("yyyy-MM-dd HH:mm"), toTime.ToString("HH:mm"));

                // ===== STEP 1: VALIDATE ROOM EXISTS =====
                var roomInfo = await _theaterClient.GetRoomInfoAsync(roomId);
                if (roomInfo == null)
                {
                    _logger.LogWarning("❌ Room {RoomId} not found", roomId);
                    return new List<ShowtimeDto>();
                }

                // ===== STEP 2: VALIDATE TIME RANGE =====
                if (fromTime >= toTime)
                {
                    _logger.LogWarning("❌ Invalid time range: fromTime >= toTime");
                    throw new ArgumentException("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc");
                }

                // ===== STEP 3: GET CONFLICTING SHOWTIMES =====
                var conflicts = await _unitOfWork.Showtimes.GetConflictingShowtimesAsync(
                    roomId,
                    fromTime,
                    toTime,
                    excludeShowtimeId: null);

                if (!conflicts.Any())
                {
                    _logger.LogInformation(
                        "✅ No conflicts found in Room {RoomId} during the specified time",
                        roomId);
                    return new List<ShowtimeDto>();
                }

                _logger.LogWarning(
                    "⚠️ Found {Count} conflicting showtimes in Room {RoomId}",
                    conflicts.Count, roomId);

                // ===== STEP 4: ENRICH WITH MOVIE INFO =====
                var movieIds = conflicts.Select(s => s.MovieId).Distinct().ToList();

                var movieInfoTasks = movieIds.Select(id => _movieClient.GetMovieInfoAsync(id));
                var movieInfos = await Task.WhenAll(movieInfoTasks);
                var movieDict = movieInfos.Where(m => m != null).ToDictionary(m => m!.MovieId, m => m!);

                // ===== STEP 5: BUILD RESPONSE DTOs =====
                var conflictDtos = conflicts.Select(s =>
                {
                    var movie = movieDict.GetValueOrDefault(s.MovieId);
                    return new ShowtimeDto
                    {
                        ShowtimeId = s.ShowtimeId,
                        MovieId = s.MovieId,
                        MovieTitle = movie?.Title ?? "Unknown Movie",
                        MoviePosterUrl = movie?.PosterUrl,
                        MovieDuration = movie?.Duration ?? 0,
                        MovieRating = movie?.Rating ?? "",

                        RoomId = s.RoomId,
                        RoomName = roomInfo.RoomName,
                        RoomType = roomInfo.RoomType,

                        CinemaId = s.CinemaId,
                        CinemaName = roomInfo.CinemaName,

                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        BasePrice = s.BasePrice,
                        Status = s.Status,

                        TotalSeats = s.TotalSeats,
                        SoldSeats = s.SoldSeats,
                        ReservedSeats = s.ReservedSeats,
                        AvailableSeats = s.AvailableSeats,

                        Notes = s.Notes,
                        CreatedAt = s.CreatedAt
                    };
                })
                .OrderBy(s => s.StartTime)
                .ToList();

                // ===== STEP 6: LOG CONFLICTS =====
                foreach (var conflict in conflictDtos)
                {
                    _logger.LogInformation(
                        "⚠️ Conflict: Showtime {ShowtimeId} ({Movie}) at {StartTime} - {EndTime}",
                        conflict.ShowtimeId,
                        conflict.MovieTitle,
                        conflict.StartTime.ToString("HH:mm"),
                        conflict.EndTime.ToString("HH:mm"));
                }

                return conflictDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error checking schedule conflicts for Room {RoomId}", roomId);
                throw;
            }
        }

        // ===== API #16: UPDATE SHOWTIME PRICING (ADMIN) =====

        /// <summary>
        /// Cập nhật giá linh hoạt cho suất chiếu
        /// ✅ Cập nhật BasePrice + phần trăm tăng giá cho VIP/Couple
        /// ✅ Có thể áp dụng cho ghế đã reserve/sold (rủi ro cao)
        /// ✅ Log đầy đủ lý do thay đổi giá
        /// </summary>
        public async Task<ShowtimeDto?> UpdateShowtimePricingAsync(
            int showtimeId,
            UpdateShowtimePricingDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "💰 Updating pricing for Showtime {ShowtimeId}: BasePrice={BasePrice}, VIP={VIP}%, Couple={Couple}%",
                    showtimeId, dto.BasePrice, dto.VipPricePercent, dto.CouplePricePercent);

                // ===== STEP 1: VALIDATE SHOWTIME EXISTS =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return null;
                }

                // ===== STEP 2: BUSINESS RULES =====

                // Rule 1: Không cho phép cập nhật giá nếu showtime đã bắt đầu
                if (showtime.StartTime <= DateTime.UtcNow)
                {
                    _logger.LogWarning(
                        "❌ Cannot update pricing for Showtime {ShowtimeId}: Already started",
                        showtimeId);
                    return null;
                }

                // Rule 2: Không cho phép cập nhật nếu showtime bị cancel
                if (showtime.Status == "Cancelled")
                {
                    _logger.LogWarning(
                        "❌ Cannot update pricing for Showtime {ShowtimeId}: Status is Cancelled",
                        showtimeId);
                    return null;
                }

                // Rule 3: Warning nếu có ghế sold và không ApplyToExistingReservations
                if (showtime.SoldSeats > 0 && !dto.ApplyToExistingReservations)
                {
                    _logger.LogWarning(
                        "⚠️ Showtime {ShowtimeId} has {SoldSeats} sold seats. Only updating Available seats.",
                        showtimeId, showtime.SoldSeats);
                }

                // ===== STEP 3: BEGIN TRANSACTION =====
                await _unitOfWork.BeginTransactionAsync();

                try
                {
                    // ===== STEP 4: UPDATE SHOWTIME BASE PRICE =====
                    var oldBasePrice = showtime.BasePrice;
                    showtime.BasePrice = dto.BasePrice;
                    showtime.UpdatedAt = DateTime.UtcNow;

                    // Append pricing change to Notes
                    var pricingNote = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm}] Giá cập nhật: {oldBasePrice:N0}đ → {dto.BasePrice:N0}đ";
                    if (!string.IsNullOrWhiteSpace(dto.PriceUpdateReason))
                    {
                        pricingNote += $" (Lý do: {dto.PriceUpdateReason})";
                    }

                    showtime.Notes = string.IsNullOrEmpty(showtime.Notes)
                        ? pricingNote
                        : $"{showtime.Notes}\n{pricingNote}";

                    await _unitOfWork.Showtimes.UpdateAsync(showtime);

                    // ===== STEP 5: UPDATE SEATS PRICING =====
                    var seats = await _unitOfWork.ShowtimeSeats.GetByShowtimeIdAsync(showtimeId);

                    var seatsToUpdate = dto.ApplyToExistingReservations
                        ? seats // Cập nhật tất cả
                        : seats.Where(s => s.Status == "Available").ToList(); // Chỉ Available

                    _logger.LogInformation(
                        "📝 Updating pricing for {Count}/{Total} seats",
                        seatsToUpdate.Count, seats.Count);

                    foreach (var seat in seatsToUpdate)
                    {
                        // Tính lại SeatExtraPrice dựa trên SeatType
                        decimal extraPrice = 0;

                        if (seat.SeatType == "VIP" && dto.VipPricePercent.HasValue)
                        {
                            extraPrice = dto.BasePrice * dto.VipPricePercent.Value / 100;
                        }
                        else if (seat.SeatType == "Couple" && dto.CouplePricePercent.HasValue)
                        {
                            extraPrice = dto.BasePrice * dto.CouplePricePercent.Value / 100;
                        }
                        else if (seat.SeatType == "VIP")
                        {
                            // Giữ nguyên phần trăm cũ nếu không cung cấp VipPricePercent
                            var oldPercent = seat.SeatExtraPrice / oldBasePrice * 100;
                            extraPrice = dto.BasePrice * oldPercent / 100;
                        }
                        else if (seat.SeatType == "Couple")
                        {
                            // Giữ nguyên phần trăm cũ
                            var oldPercent = seat.SeatExtraPrice / oldBasePrice * 100;
                            extraPrice = dto.BasePrice * oldPercent / 100;
                        }

                        seat.SeatExtraPrice = Math.Round(extraPrice, 0); // Làm tròn
                        seat.FinalPrice = dto.BasePrice + seat.SeatExtraPrice;
                        seat.UpdatedAt = DateTime.UtcNow;
                    }

                    if (seatsToUpdate.Any())
                    {
                        await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seatsToUpdate);
                    }

                    await _unitOfWork.CommitTransactionAsync();

                    _logger.LogInformation(
                        "✅ Successfully updated pricing for Showtime {ShowtimeId} ({Count} seats affected)",
                        showtimeId, seatsToUpdate.Count);

                    // ===== STEP 6: RETURN UPDATED DTO =====
                    return await MapToShowtimeDto(showtime);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error updating pricing, rolling back");
                    await _unitOfWork.RollbackTransactionAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error updating showtime pricing");
                throw;
            }
        }

        // API #17: CONFIRM BOOKING (INTERNAL - FROM BOOKING SERVICE)
        /// <summary>
        /// BookingService xác nhận đặt vé thành công → chuyển ghế sang "Sold"
        /// ✅ Gọi từ BookingService sau khi thanh toán thành công
        /// ✅ Chuyển Reserved → Sold
        /// ✅ Transaction-safe
        /// </summary>
        public async Task<bool> ConfirmBookingAsync(int showtimeId, ConfirmBookingDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "💰 Confirming Booking {BookingId} for User {UserId} in Showtime {ShowtimeId} ({Count} seats)",
                    dto.BookingId, dto.UserId, showtimeId, dto.SeatIds.Count);

                // ===== VALIDATION 1: Showtime exists =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return false;
                }

                // ===== VALIDATION 2: Ghế phải Reserved bởi user này =====
                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(dto.SeatIds);

                var invalidSeats = seats.Where(s =>
                    s.ShowtimeId != showtimeId ||
                    s.Status != "Reserved" ||
                    s.ReservedByUserId != dto.UserId).ToList();

                if (invalidSeats.Any())
                {
                    _logger.LogWarning(
                        "❌ Cannot confirm booking {BookingId}: some seats are not reserved by User {UserId}",
                        dto.BookingId, dto.UserId);
                    return false;
                }

                // ===== STEP 1: Confirm seats qua SeatService =====
                var confirmSuccess = await _seatService.ConfirmSeatsAsync(
                    showtimeId,
                    dto.SeatIds,
                    dto.BookingId);

                if (!confirmSuccess)
                {
                    _logger.LogWarning("❌ Failed to confirm seats for Booking {BookingId}", dto.BookingId);
                    return false;
                }

                _logger.LogInformation(
                    "✅ Successfully confirmed Booking {BookingId} for User {UserId} ({Count} seats sold)",
                    dto.BookingId, dto.UserId, dto.SeatIds.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error confirming Booking {BookingId} in Showtime {ShowtimeId}",
                    dto.BookingId, showtimeId);
                throw;
            }
        }

        // API #18: CANCEL BOOKING (INTERNAL - FROM BOOKING SERVICE)
        /// <summary>
        /// BookingService hủy booking → giải phóng ghế
        /// ✅ Gọi khi refund/cancel booking
        /// ✅ Chuyển Sold → Available
        /// ✅ Transaction-safe
        /// </summary>
        public async Task<bool> CancelBookingAsync(int showtimeId, CancelBookingDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🔙 Canceling Booking {BookingId} in Showtime {ShowtimeId} ({Count} seats)",
                    dto.BookingId, showtimeId, dto.SeatIds.Count);

                // ===== VALIDATION 1: Showtime exists =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return false;
                }

                // ===== VALIDATION 2: Không được cancel nếu showtime đã bắt đầu =====
                if (showtime.StartTime <= DateTime.UtcNow)
                {
                    _logger.LogWarning(
                        "❌ Cannot cancel Booking {BookingId}: Showtime {ShowtimeId} already started",
                        dto.BookingId, showtimeId);
                    return false;
                }

                // ===== VALIDATION 3: Ghế phải Sold và thuộc BookingId này =====
                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(dto.SeatIds);

                var invalidSeats = seats.Where(s =>
                    s.ShowtimeId != showtimeId ||
                    s.Status != "Sold" ||
                    s.BookingId != dto.BookingId).ToList();

                if (invalidSeats.Any())
                {
                    _logger.LogWarning(
                        "❌ Cannot cancel booking {BookingId}: some seats are not sold or don't belong to this booking",
                        dto.BookingId);
                    return false;
                }

                // ===== STEP 1: Cancel seats qua SeatService =====
                var cancelSuccess = await _seatService.CancelSeatsAsync(showtimeId, dto.SeatIds);

                if (!cancelSuccess)
                {
                    _logger.LogWarning("❌ Failed to cancel seats for Booking {BookingId}", dto.BookingId);
                    return false;
                }

                _logger.LogInformation(
                    "✅ Successfully canceled Booking {BookingId} ({Count} seats released)",
                    dto.BookingId, dto.SeatIds.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error canceling Booking {BookingId} in Showtime {ShowtimeId}",
                    dto.BookingId, showtimeId);
                throw;
            }
        }

        // API #19: VALIDATE SHOWTIME (INTERNAL)
        /// <summary>
        /// Validate suất chiếu cho BookingService
        /// Check: tồn tại, active, chưa bắt đầu
        /// </summary>
        public async Task<ShowtimeValidationDto> ValidateShowtimeAsync(int showtimeId)
        {
            try
            {
                _logger.LogInformation("🔍 Validating Showtime {ShowtimeId}", showtimeId);

                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);

                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return new ShowtimeValidationDto
                    {
                        IsValid = false,
                        ShowtimeId = showtimeId,
                        ErrorMessage = "Suất chiếu không tồn tại"
                    };
                }

                // Check status
                if (showtime.Status != "Active")
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} is not active (Status: {Status})",
                        showtimeId, showtime.Status);
                    return new ShowtimeValidationDto
                    {
                        IsValid = false,
                        ShowtimeId = showtimeId,
                        Status = showtime.Status,
                        ErrorMessage = $"Suất chiếu không khả dụng (Trạng thái: {showtime.Status})"
                    };
                }

                // Check thời gian (phải còn ít nhất 10 phút)
                var now = DateTime.UtcNow;
                var timeUntilStart = showtime.StartTime - now;

                if (timeUntilStart.TotalMinutes < 10)
                {
                    _logger.LogWarning(
                        "❌ Showtime {ShowtimeId} starts too soon ({Minutes} minutes)",
                        showtimeId, timeUntilStart.TotalMinutes);
                    return new ShowtimeValidationDto
                    {
                        IsValid = false,
                        ShowtimeId = showtimeId,
                        Status = showtime.Status,
                        StartTime = showtime.StartTime,
                        ErrorMessage = "Suất chiếu sắp bắt đầu (ít hơn 10 phút)"
                    };
                }

                // Check available seats
                if (showtime.AvailableSeats <= 0)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} has no available seats", showtimeId);
                    return new ShowtimeValidationDto
                    {
                        IsValid = false,
                        ShowtimeId = showtimeId,
                        Status = showtime.Status,
                        StartTime = showtime.StartTime,
                        AvailableSeats = showtime.AvailableSeats,
                        ErrorMessage = "Suất chiếu đã hết ghế"
                    };
                }

                // Get movie & room info
                var movieInfo = await _movieClient.GetMovieInfoAsync(showtime.MovieId);
                var roomInfo = await _theaterClient.GetRoomInfoAsync(showtime.RoomId);

                _logger.LogInformation("✅ Showtime {ShowtimeId} is valid", showtimeId);

                return new ShowtimeValidationDto
                {
                    IsValid = true,
                    ShowtimeId = showtimeId,
                    MovieId = showtime.MovieId,
                    MovieTitle = movieInfo?.Title ?? "Unknown",
                    CinemaId = showtime.CinemaId,
                    CinemaName = roomInfo?.CinemaName ?? "Unknown",
                    RoomId = showtime.RoomId,
                    RoomName = roomInfo?.RoomName ?? "Unknown",
                    StartTime = showtime.StartTime,
                    EndTime = showtime.EndTime,
                    BasePrice = showtime.BasePrice,
                    Status = showtime.Status,
                    TotalSeats = showtime.TotalSeats,
                    AvailableSeats = showtime.AvailableSeats,
                    ReservedSeats = showtime.ReservedSeats,
                    SoldSeats = showtime.SoldSeats
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error validating Showtime {ShowtimeId}", showtimeId);
                return new ShowtimeValidationDto
                {
                    IsValid = false,
                    ShowtimeId = showtimeId,
                    ErrorMessage = "Lỗi hệ thống khi validate suất chiếu"
                };
            }
        }

        /// <summary>
        /// API #20: Kiểm tra ghế có available không
        /// ✅ Trả về chi tiết trạng thái từng ghế
        /// ✅ Dùng cho BookingService để verify trước khi confirm
        /// </summary>
        public async Task<SeatAvailabilityDto> CheckSeatAvailabilityAsync(int showtimeId, List<int> seatIds)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 Checking availability for {Count} seats in Showtime {ShowtimeId}",
                    seatIds.Count, showtimeId);

                // ===== STEP 1: VALIDATE SHOWTIME EXISTS =====
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime == null)
                {
                    _logger.LogWarning("❌ Showtime {ShowtimeId} not found", showtimeId);
                    return new SeatAvailabilityDto
                    {
                        ShowtimeId = showtimeId,
                        AllSeatsAvailable = false,
                        AvailableSeatIds = new List<int>(),
                        UnavailableSeatIds = seatIds,
                        SeatStatuses = seatIds.ToDictionary(id => id, _ => "ShowtimeNotFound")
                    };
                }

                // ===== STEP 2: GET SEAT STATUSES =====
                var seatStatuses = await _unitOfWork.ShowtimeSeats.GetSeatStatusesAsync(showtimeId, seatIds);

                // ===== STEP 3: CHECK FOR MISSING SEATS =====
                var missingSeatIds = seatIds.Except(seatStatuses.Keys).ToList();
                if (missingSeatIds.Any())
                {
                    _logger.LogWarning(
                        "⚠️ {Count} seats not found in Showtime {ShowtimeId}: {SeatIds}",
                        missingSeatIds.Count, showtimeId, string.Join(", ", missingSeatIds));

                    // Add missing seats to status dictionary
                    foreach (var missingSeatId in missingSeatIds)
                    {
                        seatStatuses[missingSeatId] = "SeatNotFound";
                    }
                }

                // ===== STEP 4: CATEGORIZE SEATS =====
                var availableSeatIds = seatStatuses
                    .Where(kvp => kvp.Value == "Available")
                    .Select(kvp => kvp.Key)
                    .ToList();

                var unavailableSeatIds = seatStatuses
                    .Where(kvp => kvp.Value != "Available")
                    .Select(kvp => kvp.Key)
                    .ToList();

                var allSeatsAvailable = unavailableSeatIds.Count == 0;

                // ===== STEP 5: BUILD RESPONSE =====
                var result = new SeatAvailabilityDto
                {
                    ShowtimeId = showtimeId,
                    AllSeatsAvailable = allSeatsAvailable,
                    AvailableSeatIds = availableSeatIds,
                    UnavailableSeatIds = unavailableSeatIds,
                    SeatStatuses = seatStatuses
                };

                // ===== STEP 6: LOG RESULT =====
                if (allSeatsAvailable)
                {
                    _logger.LogInformation(
                        "✅ All {Count} seats are available in Showtime {ShowtimeId}",
                        seatIds.Count, showtimeId);
                }
                else
                {
                    _logger.LogWarning(
                        "⚠️ {UnavailableCount}/{TotalCount} seats are unavailable in Showtime {ShowtimeId}",
                        unavailableSeatIds.Count, seatIds.Count, showtimeId);

                    // Log chi tiết ghế unavailable
                    var statusGroups = unavailableSeatIds
                        .GroupBy(id => seatStatuses[id])
                        .Select(g => $"{g.Key}: [{string.Join(", ", g)}]");

                    _logger.LogInformation(
                        "📊 Unavailable seats breakdown: {Breakdown}",
                        string.Join(" | ", statusGroups));
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "❌ Error checking seat availability for Showtime {ShowtimeId}",
                    showtimeId);
                throw;
            }
        }

        public async Task<List<int>> GetReservedSeatIdsByUserAsync(int showtimeId, string userId)
        {
            var seats = await _unitOfWork.ShowtimeSeats
                .GetReservedSeatsByUserAsync(showtimeId, userId);

            // Filter thêm theo thời gian nếu repo chưa làm
            var activeSeats = seats
                .Where(s => s.ReservedUntil > DateTime.UtcNow)
                .Select(s => s.ShowtimeSeatId)
                .ToList();

            return activeSeats;
        }

        public async Task<List<ShowtimeSeatDto>> GetSeatsByIdsAsync(
            int showtimeId,
            List<int> seatIds)
        {
            var seats = await _showtimeSeatRepository.GetByIdsAsync(seatIds);

            return seats
                .Where(s => s.ShowtimeId == showtimeId)
                .Select(s => new ShowtimeSeatDto
                {
                    ShowtimeSeatId = s.ShowtimeSeatId,
                    ShowtimeId = s.ShowtimeId,
                    SeatTemplateId = s.SeatTemplateId,
                    SeatRow = s.SeatRow,
                    SeatNumber = s.SeatNumber,
                    SeatLabel = s.SeatLabel,
                    SeatType = s.SeatType,
                    SeatExtraPrice = s.SeatExtraPrice,
                    FinalPrice = s.FinalPrice,
                    Status = s.Status,
                    ReservedUntil = s.ReservedUntil
                })
                .ToList();
        }


        /// <summary>
        /// Helper method: Map Showtime entity sang ShowtimeDto
        /// </summary>
        private async Task<ShowtimeDto> MapToShowtimeDto(Showtime showtime)
        {
            // Get movie & room info
            var movieInfo = await _movieClient.GetMovieInfoAsync(showtime.MovieId);
            var roomInfo = await _theaterClient.GetRoomInfoAsync(showtime.RoomId);

            return new ShowtimeDto
            {
                ShowtimeId = showtime.ShowtimeId,
                MovieId = showtime.MovieId,
                MovieTitle = movieInfo?.Title ?? "Unknown Movie",
                MoviePosterUrl = movieInfo?.PosterUrl,
                MovieDuration = movieInfo?.Duration ?? 0,
                MovieRating = movieInfo?.Rating ?? "",

                RoomId = showtime.RoomId,
                RoomName = roomInfo?.RoomName ?? "Unknown Room",
                RoomType = roomInfo?.RoomType ?? "",

                CinemaId = showtime.CinemaId,
                CinemaName = roomInfo?.CinemaName ?? "Unknown Cinema",

                StartTime = showtime.StartTime,
                EndTime = showtime.EndTime,
                BasePrice = showtime.BasePrice,
                Status = showtime.Status,

                TotalSeats = showtime.TotalSeats,
                SoldSeats = showtime.SoldSeats,
                ReservedSeats = showtime.ReservedSeats,
                AvailableSeats = showtime.AvailableSeats,

                Notes = showtime.Notes,
                CreatedAt = showtime.CreatedAt
            };
        }
    }
}