using TheaterService.DTOs.Cinema;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Room;
using TheaterService.Models;
using TheaterService.Repositories.Interface;
using TheaterService.Services.Interface;

namespace TheaterService.Services
{
    public class CinemaService : ICinemaService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CinemaService> _logger;

        public CinemaService(IUnitOfWork unitOfWork, ILogger<CinemaService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        // ===== PUBLIC APIs =====

        public async Task<PaginatedResultDto<CinemaDto>> GetCinemasAsync(
            int pageNumber, 
            int pageSize, 
            string? search = null, 
            bool? isActive = null)
        {
            try
            {
                // Mặc định chỉ lấy cinema active nếu không truyền isActive
                var activeFilter = isActive ?? true;

                var (cinemas, totalCount) = await _unitOfWork.Cinemas.GetPagedAsync(
                    pageNumber, 
                    pageSize, 
                    search, 
                    activeFilter
                );

                var cinemaDtos = cinemas.Select(c => MapToCinemaDto(c)).ToList();

                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                return new PaginatedResultDto<CinemaDto>
                {
                    Items = cinemaDtos,
                    TotalCount = totalCount,
                    Page = pageNumber,
                    PageSize = pageSize,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cinemas");
                throw;
            }
        }

        public async Task<CinemaDto?> GetCinemaByIdAsync(int cinemaId)
        {
            try
            {
                var cinema = await _unitOfWork.Cinemas.GetByIdAsync(cinemaId);
                
                if (cinema == null || !cinema.IsActive)
                    return null;

                return MapToCinemaDto(cinema);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cinema by id: {CinemaId}", cinemaId);
                throw;
            }
        }

        public async Task<CinemaWithRoomsDto?> GetCinemaWithRoomsAsync(int cinemaId)
        {
            try
            {
                var cinema = await _unitOfWork.Cinemas.GetByIdWithRoomsAsync(cinemaId);
                
                if (cinema == null || !cinema.IsActive)
                    return null;

                return MapToCinemaWithRoomsDto(cinema);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cinema with rooms: {CinemaId}", cinemaId);
                throw;
            }
        }

        // ===== ADMIN APIs =====

        public async Task<CinemaDto?> CreateCinemaAsync(CreateCinemaDto dto)
        {
            try
            {
                var cinema = new Cinema
                {
                    CinemaName = dto.CinemaName,
                    Address = dto.Address,
                    PhoneNumber = dto.PhoneNumber,
                    Description = dto.Description,
                    ImageUrl = dto.ImageUrl,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Cinemas.CreateAsync(cinema);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Created cinema: {CinemaName}", cinema.CinemaName);

                return MapToCinemaDto(cinema);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating cinema");
                throw;
            }
        }

        public async Task<CinemaDto?> UpdateCinemaAsync(int cinemaId, UpdateCinemaDto dto)
        {
            try
            {
                var cinema = await _unitOfWork.Cinemas.GetByIdAsync(cinemaId);
                
                if (cinema == null)
                    return null;

                // Chỉ update các field có giá trị
                if (!string.IsNullOrWhiteSpace(dto.CinemaName))
                    cinema.CinemaName = dto.CinemaName;
                
                if (dto.Address != null)
                    cinema.Address = dto.Address;
                
                if (dto.PhoneNumber != null)
                    cinema.PhoneNumber = dto.PhoneNumber;
                
                if (dto.Description != null)
                    cinema.Description = dto.Description;
                
                if (dto.ImageUrl != null)
                    cinema.ImageUrl = dto.ImageUrl;
                
                if (dto.IsActive.HasValue)
                    cinema.IsActive = dto.IsActive.Value;

                cinema.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Cinemas.UpdateAsync(cinema);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Updated cinema: {CinemaId}", cinemaId);

                return MapToCinemaDto(cinema);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cinema: {CinemaId}", cinemaId);
                throw;
            }
        }

        public async Task<bool> DeleteCinemaAsync(int cinemaId)
        {
            try
            {
                var result = await _unitOfWork.Cinemas.DeleteAsync(cinemaId);
                
                if (result)
                {
                    await _unitOfWork.SaveChangesAsync();
                    _logger.LogInformation("Deleted cinema: {CinemaId}", cinemaId);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting cinema: {CinemaId}", cinemaId);
                throw;
            }
        }

        public async Task<CinemaDto?> RestoreCinemaAsync(int cinemaId)
        {
            try
            {
                var result = await _unitOfWork.Cinemas.RestoreAsync(cinemaId);
                
                if (!result)
                    return null;

                await _unitOfWork.SaveChangesAsync();

                var cinema = await _unitOfWork.Cinemas.GetByIdAsync(cinemaId);
                
                _logger.LogInformation("Restored cinema: {CinemaId}", cinemaId);

                return cinema != null ? MapToCinemaDto(cinema) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring cinema: {CinemaId}", cinemaId);
                throw;
            }
        }

        public async Task<PaginatedResultDto<CinemaDto>> GetAllCinemasForAdminAsync(
            int pageNumber, 
            int pageSize, 
            bool? isActive = null)
        {
            try
            {
                var (cinemas, totalCount) = await _unitOfWork.Cinemas.GetPagedAsync(
                    pageNumber, 
                    pageSize, 
                    null, 
                    isActive
                );

                var cinemaDtos = cinemas.Select(c => MapToCinemaDto(c)).ToList();

                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                return new PaginatedResultDto<CinemaDto>
                {
                    Items = cinemaDtos,
                    TotalCount = totalCount,
                    Page = pageNumber,
                    PageSize = pageSize,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all cinemas for admin");
                throw;
            }
        }

        // ===== INTERNAL APIs =====

        public async Task<List<CinemaWithRoomsDto>> GetCinemasWithRoomsForInternalAsync()
        {
            try
            {
                var cinemas = await _unitOfWork.Cinemas.GetCinemasWithRoomsAsync();
                return cinemas.Select(c => MapToCinemaWithRoomsDto(c)).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cinemas with rooms for internal");
                throw;
            }
        }

        public async Task<bool> IsCinemaActiveAsync(int cinemaId)
        {
            try
            {
                return await _unitOfWork.Cinemas.IsActiveAsync(cinemaId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if cinema is active: {CinemaId}", cinemaId);
                throw;
            }
        }

        // ===== PRIVATE MAPPING METHODS =====

        private CinemaDto MapToCinemaDto(Cinema cinema)
        {
            return new CinemaDto
            {
                CinemaId = cinema.CinemaId,
                CinemaName = cinema.CinemaName,
                Address = cinema.Address,
                PhoneNumber = cinema.PhoneNumber,
                Description = cinema.Description,
                ImageUrl = cinema.ImageUrl,
                IsActive = cinema.IsActive,
                TotalRooms = cinema.Rooms?.Count(r => r.IsActive) ?? 0,
                CreatedAt = cinema.CreatedAt,
                UpdatedAt = cinema.UpdatedAt
            };
        }

        private CinemaWithRoomsDto MapToCinemaWithRoomsDto(Cinema cinema)
        {
            return new CinemaWithRoomsDto
            {
                CinemaId = cinema.CinemaId,
                CinemaName = cinema.CinemaName,
                Address = cinema.Address,
                PhoneNumber = cinema.PhoneNumber,
                ImageUrl = cinema.ImageUrl,
                IsActive = cinema.IsActive,
                Rooms = cinema.Rooms?
                    .Where(r => r.IsActive)
                    .Select(r => MapToRoomDto(r, cinema.CinemaName))
                    .ToList() ?? new List<RoomDto>()
            };
        }

        private RoomDto MapToRoomDto(Room room, string cinemaName)
        {
            return new RoomDto
            {
                RoomId = room.RoomId,
                CinemaId = room.CinemaId,
                CinemaName = cinemaName,
                RoomName = room.RoomName,
                TotalSeats = room.TotalSeats,
                RoomType = room.RoomType,
                RowCount = room.RowCount,
                SeatsPerRow = room.SeatsPerRow,
                IsActive = room.IsActive,
                CreatedAt = room.CreatedAt,
                UpdatedAt = room.UpdatedAt
            };
        }
    }
}