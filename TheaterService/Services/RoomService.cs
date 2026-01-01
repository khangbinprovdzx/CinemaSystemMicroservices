using TheaterService.DTOs.Room;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Seat;
using TheaterService.Models;
using TheaterService.Repositories.Interface;
using TheaterService.Services.Interface;
using TheaterService.Enums;
using System.ComponentModel.DataAnnotations;


namespace TheaterService.Services
{
    public class RoomService : IRoomService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<RoomService> _logger;

        public RoomService(IUnitOfWork unitOfWork, ILogger<RoomService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        // ===== PUBLIC APIs =====

        public async Task<RoomDto?> GetRoomByIdAsync(int roomId)
        {
            try
            {
                var room = await _unitOfWork.Rooms.GetByIdWithCinemaAsync(roomId);

                if (room == null || !room.IsActive)
                    return null;

                return MapToRoomDto(room);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room by id: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<RoomLayoutDto?> GetRoomLayoutAsync(int roomId)
        {
            try
            {
                var room = await _unitOfWork.Rooms.GetByIdWithSeatsAsync(roomId);

                if (room == null || !room.IsActive)
                    return null;

                // Lấy danh sách ghế active
                var seats = await _unitOfWork.SeatTemplates.GetByRoomIdWithDetailsAsync(roomId);
                var activeSeats = seats.Where(s => s.IsActive).ToList();

                return MapToRoomLayoutDto(room, activeSeats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room layout: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<List<RoomDto>> GetRoomsByCinemaIdAsync(int cinemaId)
        {
            try
            {
                var rooms = await _unitOfWork.Rooms.GetByCinemaIdAsync(cinemaId);

                // Lấy thông tin cinema để map vào DTO
                var cinema = await _unitOfWork.Cinemas.GetByIdAsync(cinemaId);
                var cinemaName = cinema?.CinemaName ?? string.Empty;

                return rooms.Select(r => MapToRoomDto(r, cinemaName)).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting rooms by cinema: {CinemaId}", cinemaId);
                throw;
            }
        }

        // ===== ADMIN APIs =====

        public async Task<RoomDto?> CreateRoomAsync(CreateRoomDto dto)
        {
            try
            {
                // Kiểm tra cinema có tồn tại không
                var cinema = await _unitOfWork.Cinemas.GetByIdAsync(dto.CinemaId);
                if (cinema == null || !cinema.IsActive)
                {
                    _logger.LogWarning("Cinema not found or inactive: {CinemaId}", dto.CinemaId);
                    throw new ValidationException($"Rạp chiếu với ID {dto.CinemaId} không tồn tại hoặc đã bị vô hiệu.");
                }

                // Kiểm tra tên phòng đã tồn tại chưa
                var exists = await _unitOfWork.Rooms.ExistsInCinemaAsync(dto.CinemaId, dto.RoomName);
                if (exists)
                {
                    _logger.LogWarning("Room name already exists in cinema: {RoomName}", dto.RoomName);
                    throw new ValidationException($"Tên phòng '{dto.RoomName}' đã tồn tại trong rạp này.");
                }

                // Kiểm tra SeatType có tồn tại không
                var seatType = await _unitOfWork.SeatTypes.GetByIdAsync(dto.DefaultSeatTypeId);
                if (seatType == null)
                {
                    _logger.LogWarning("SeatType not found: {SeatTypeId}", dto.DefaultSeatTypeId);
                    throw new ValidationException($"Loại ghế mặc định với ID {dto.DefaultSeatTypeId} không tồn tại.");
                }

                // Gọi validation theo loại phòng
                ValidateRoom(dto);

                await _unitOfWork.BeginTransactionAsync();

                try
                {
                    // Tạo Room
                    var room = new Room
                    {
                        CinemaId = dto.CinemaId,
                        RoomName = dto.RoomName,
                        RoomType = dto.RoomType,
                        RowCount = dto.RowCount,
                        SeatsPerRow = dto.SeatsPerRow,
                        TotalSeats = dto.RowCount * dto.SeatsPerRow,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    await _unitOfWork.Rooms.CreateAsync(room);
                    await _unitOfWork.SaveChangesAsync();

                    // Tạo danh sách ghế
                    var seatTemplates = GenerateSeatTemplates(
                        room.RoomId,
                        dto.RowCount,
                        dto.SeatsPerRow,
                        dto.DefaultSeatTypeId
                    );

                    await _unitOfWork.SeatTemplates.BulkCreateAsync(seatTemplates);
                    await _unitOfWork.SaveChangesAsync();

                    await _unitOfWork.CommitTransactionAsync();

                    _logger.LogInformation("Created room with {Count} seats: {RoomName}", seatTemplates.Count, room.RoomName);

                    // Load lại room để map DTO
                    var createdRoom = await _unitOfWork.Rooms.GetByIdWithCinemaAsync(room.RoomId);
                    return createdRoom != null ? MapToRoomDto(createdRoom) : null;
                }
                catch
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    throw;
                }
            }
            catch (ValidationException vex)
            {
                _logger.LogWarning(vex, "Validation failed while creating room");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating room");
                throw;
            }
        }

        public async Task<RoomDto?> UpdateRoomAsync(int roomId, UpdateRoomDto dto)
        {
            try
            {
                var room = await _unitOfWork.Rooms.GetByIdWithCinemaAsync(roomId);

                if (room == null)
                    return null;

                // Chỉ update các field có giá trị
                if (!string.IsNullOrWhiteSpace(dto.RoomName))
                {
                    // Kiểm tra tên mới có trùng không (trừ chính nó)
                    var exists = await _unitOfWork.Rooms.ExistsInCinemaAsync(room.CinemaId, dto.RoomName);
                    if (exists && room.RoomName != dto.RoomName)
                    {
                        _logger.LogWarning("Room name already exists: {RoomName}", dto.RoomName);
                        return null;
                    }
                    room.RoomName = dto.RoomName;
                }

                if (dto.RoomType != null)
                    room.RoomType = dto.RoomType.Value;

                if (dto.IsActive.HasValue)
                    room.IsActive = dto.IsActive.Value;

                room.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Rooms.UpdateAsync(room);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Updated room: {RoomId}", roomId);

                return MapToRoomDto(room);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating room: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<bool> DeleteRoomAsync(int roomId)
        {
            try
            {
                var result = await _unitOfWork.Rooms.DeleteAsync(roomId);

                if (result)
                {
                    await _unitOfWork.SaveChangesAsync();
                    _logger.LogInformation("Deleted room: {RoomId}", roomId);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting room: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<RoomDto?> RestoreRoomAsync(int roomId)
        {
            try
            {
                var result = await _unitOfWork.Rooms.RestoreAsync(roomId);

                if (!result)
                    return null;

                await _unitOfWork.SaveChangesAsync();

                var room = await _unitOfWork.Rooms.GetByIdWithCinemaAsync(roomId);

                _logger.LogInformation("Restored room: {RoomId}", roomId);

                return room != null ? MapToRoomDto(room) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring room: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<RoomLayoutDto?> GetRoomLayoutForAdminAsync(int roomId)
        {
            try
            {
                var room = await _unitOfWork.Rooms.GetByIdWithSeatsAsync(roomId);

                if (room == null)
                    return null;

                // Admin xem tất cả ghế, kể cả inactive
                var seats = await _unitOfWork.SeatTemplates.GetByRoomIdWithDetailsAsync(roomId);

                return MapToRoomLayoutDto(room, seats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room layout for admin: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<PaginatedResultDto<RoomDto>> GetRoomsAsync(
            int pageNumber,
            int pageSize,
            int? cinemaId = null,
            bool? isActive = null)
        {
            try
            {
                // Mặc định chỉ lấy room active nếu không truyền isActive
                var activeFilter = isActive ?? true;

                var (rooms, totalCount) = await _unitOfWork.Rooms.GetPagedAsync(
                    pageNumber,
                    pageSize,
                    cinemaId,
                    activeFilter
                );

                var roomDtos = rooms.Select(r => MapToRoomDto(r)).ToList();

                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                return new PaginatedResultDto<RoomDto>
                {
                    Items = roomDtos,
                    TotalCount = totalCount,
                    Page = pageNumber,
                    PageSize = pageSize,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting rooms");
                throw;
            }
        }

        // ===== INTERNAL APIs =====

        public async Task<bool> IsRoomActiveAsync(int roomId)
        {
            try
            {
                return await _unitOfWork.Rooms.IsActiveAsync(roomId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if room is active: {RoomId}", roomId);
                throw;
            }
        }

        public async Task<Dictionary<int, bool>> ValidateRoomsAsync(List<int> roomIds)
        {
            try
            {
                var result = new Dictionary<int, bool>();

                foreach (var roomId in roomIds)
                {
                    var isActive = await _unitOfWork.Rooms.IsActiveAsync(roomId);
                    result[roomId] = isActive;
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating rooms");
                throw;
            }
        }

        public async Task<RoomDto?> GetRoomForInternalAsync(int roomId)
        {
            try
            {
                var room = await _unitOfWork.Rooms.GetByIdWithCinemaAsync(roomId);

                // Internal không check IsActive, trả về cả room inactive
                if (room == null)
                    return null;

                return MapToRoomDto(room);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room for internal: {RoomId}", roomId);
                throw;
            }
        }

        // ===== PRIVATE HELPER METHODS =====

        /// <summary>
        /// Tạo danh sách SeatTemplate tự động cho phòng mới
        /// </summary>
        private List<SeatTemplate> GenerateSeatTemplates(int roomId, int rowCount, int seatsPerRow, int defaultSeatTypeId)
        {
            var seatTemplates = new List<SeatTemplate>();
            var rows = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

            for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                var rowLabel = rows[rowIndex].ToString();

                for (int seatNum = 1; seatNum <= seatsPerRow; seatNum++)
                {
                    seatTemplates.Add(new SeatTemplate
                    {
                        RoomId = roomId,
                        SeatRow = rowLabel,
                        SeatNumber = seatNum,
                        SeatTypeId = defaultSeatTypeId,
                        IsActive = true,
                        PositionX = seatNum,
                        PositionY = rowIndex + 1
                    });
                }
            }

            return seatTemplates;
        }

        // ===== PRIVATE MAPPING METHODS =====

        private RoomDto MapToRoomDto(Room room)
        {
            return new RoomDto
            {
                RoomId = room.RoomId,
                CinemaId = room.CinemaId,
                CinemaName = room.Cinema?.CinemaName ?? string.Empty,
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

        private RoomLayoutDto MapToRoomLayoutDto(Room room, List<SeatTemplate> seats)
        {
            return new RoomLayoutDto
            {
                RoomId = room.RoomId,
                RoomName = room.RoomName,
                CinemaId = room.CinemaId,
                CinemaName = room.Cinema?.CinemaName ?? string.Empty,
                RoomType = room.RoomType,
                TotalSeats = room.TotalSeats,
                RowCount = room.RowCount,
                SeatsPerRow = room.SeatsPerRow,
                Seats = seats.Select(s => MapToSeatTemplateDto(s)).ToList()
            };
        }

        private SeatTemplateDto MapToSeatTemplateDto(SeatTemplate seat)
        {
            return new SeatTemplateDto
            {
                SeatTemplateId = seat.SeatTemplateId,
                RoomId = seat.RoomId,
                SeatRow = seat.SeatRow,
                SeatNumber = seat.SeatNumber,
                SeatLabel = $"{seat.SeatRow}{seat.SeatNumber}",
                SeatTypeId = seat.SeatTypeId,
                SeatTypeName = seat.SeatType?.TypeName ?? string.Empty,
                ExtraPrice = seat.SeatType?.ExtraPrice ?? 0,
                ColorCode = seat.SeatType?.ColorCode,
                Icon = seat.SeatType?.Icon,
                IsActive = seat.IsActive,
                PositionX = seat.PositionX,
                PositionY = seat.PositionY
            };
        }

        /// <summary>
        /// Kiểm tra cấu hình phòng hợp lệ theo loại RoomType
        /// </summary>
        private void ValidateRoom(CreateRoomDto dto)
        {
            int totalSeats = dto.RowCount * dto.SeatsPerRow;

            // Giới hạn theo loại phòng
            int maxSeats = dto.RoomType switch
            {
                RoomType.TwoD => 240,
                RoomType.ThreeD => 220,
                RoomType.IMAX => 300,
                RoomType.VIP => 100,
                _ => 200
            };

            if (totalSeats > maxSeats)
                throw new ValidationException($"Phòng {dto.RoomType} không được vượt quá {maxSeats} ghế (hiện tại: {totalSeats}).");

            if (dto.RowCount > 30)
                throw new ValidationException("Không được vượt quá 30 hàng ghế.");

            if (dto.SeatsPerRow > 25)
                throw new ValidationException("Không được vượt quá 25 ghế mỗi hàng.");

            if (dto.RowCount <= 0 || dto.SeatsPerRow <= 0)
                throw new ValidationException("Số hàng và số ghế mỗi hàng phải lớn hơn 0.");
        }
    }
}