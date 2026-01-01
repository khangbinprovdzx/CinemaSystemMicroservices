using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheaterService.DTOs.Seat;
using TheaterService.Models;
using TheaterService.Repositories.Interface;
using TheaterService.Services.Interface;

namespace TheaterService.Services
{
    public class SeatTemplateService : ISeatTemplateService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SeatTemplateService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // ===== ADMIN APIs =====

        /// <summary>
        /// Lấy chi tiết 1 ghế template
        /// </summary>
        public async Task<SeatTemplateDto?> GetSeatTemplateByIdAsync(int seatTemplateId)
        {
            var seat = await _unitOfWork.SeatTemplates.GetByIdWithDetailsAsync(seatTemplateId);
            if (seat == null)
                return null;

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
        /// Lấy tất cả ghế của 1 phòng
        /// </summary>
        public async Task<List<SeatTemplateDto>> GetSeatTemplatesByRoomIdAsync(int roomId)
        {
            var seats = await _unitOfWork.SeatTemplates.GetByRoomIdWithDetailsAsync(roomId);

            return seats.Select(s => new SeatTemplateDto
            {
                SeatTemplateId = s.SeatTemplateId,
                RoomId = s.RoomId,
                SeatRow = s.SeatRow,
                SeatNumber = s.SeatNumber,
                SeatLabel = $"{s.SeatRow}{s.SeatNumber}",
                SeatTypeId = s.SeatTypeId,
                SeatTypeName = s.SeatType?.TypeName ?? string.Empty,
                ExtraPrice = s.SeatType?.ExtraPrice ?? 0,
                ColorCode = s.SeatType?.ColorCode,
                Icon = s.SeatType?.Icon,
                IsActive = s.IsActive,
                PositionX = s.PositionX,
                PositionY = s.PositionY
            }).ToList();
        }

        /// <summary>
        /// API 21: Cập nhật 1 ghế template (đổi loại, vị trí...)
        /// </summary>
        public async Task<SeatTemplateDto?> UpdateSeatTemplateAsync(int seatTemplateId, UpdateSeatTemplateDto dto)
        {
            var seat = await _unitOfWork.SeatTemplates.GetByIdWithDetailsAsync(seatTemplateId);
            if (seat == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy ghế với ID {seatTemplateId}");
            }

            // Cập nhật loại ghế nếu có
            if (dto.SeatTypeId.HasValue)
            {
                var seatTypeExists = await _unitOfWork.SeatTypes.GetByIdAsync(dto.SeatTypeId.Value);
                if (seatTypeExists == null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy loại ghế với ID {dto.SeatTypeId.Value}");
                }
                seat.SeatTypeId = dto.SeatTypeId.Value;
            }

            // Cập nhật vị trí nếu có
            if (dto.PositionX.HasValue)
                seat.PositionX = dto.PositionX.Value;

            if (dto.PositionY.HasValue)
                seat.PositionY = dto.PositionY.Value;

            // Cập nhật trạng thái nếu có
            if (dto.IsActive.HasValue)
                seat.IsActive = dto.IsActive.Value;

            await _unitOfWork.SeatTemplates.UpdateAsync(seat);
            await _unitOfWork.SaveChangesAsync();

            // Reload để lấy thông tin SeatType mới
            seat = await _unitOfWork.SeatTemplates.GetByIdWithDetailsAsync(seatTemplateId);

            return new SeatTemplateDto
            {
                SeatTemplateId = seat!.SeatTemplateId,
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
        /// API 22: Cập nhật nhiều ghế cùng lúc (VD: đổi hàng F thành VIP)
        /// </summary>
        public async Task<bool> BulkUpdateSeatsAsync(BulkUpdateSeatsDto dto)
        {
            if (dto.SeatTemplateIds == null || !dto.SeatTemplateIds.Any())
            {
                throw new ArgumentException("Danh sách ghế không được rỗng");
            }

            // Kiểm tra SeatType nếu đổi loại
            if (dto.NewSeatTypeId.HasValue)
            {
                var seatTypeExists = await _unitOfWork.SeatTypes.GetByIdAsync(dto.NewSeatTypeId.Value);
                if (seatTypeExists == null)
                {
                    throw new KeyNotFoundException($"Không tìm thấy loại ghế với ID {dto.NewSeatTypeId.Value}");
                }

                await _unitOfWork.SeatTemplates.BulkUpdateSeatTypeAsync(
                    dto.SeatTemplateIds,
                    dto.NewSeatTypeId.Value);
            }

            // Cập nhật trạng thái nếu có
            if (dto.IsActive.HasValue)
            {
                await _unitOfWork.SeatTemplates.BulkUpdateIsActiveAsync(
                    dto.SeatTemplateIds,
                    dto.IsActive.Value);
            }

            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// API 23: Vô hiệu hóa ghế (bị hỏng vĩnh viễn)
        /// </summary>
        public async Task<bool> DeactivateSeatAsync(int seatTemplateId)
        {
            var seat = await _unitOfWork.SeatTemplates.GetByIdAsync(seatTemplateId);
            if (seat == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy ghế với ID {seatTemplateId}");
            }

            if (!seat.IsActive)
            {
                throw new InvalidOperationException("Ghế này đã bị vô hiệu hóa trước đó");
            }

            seat.IsActive = false;
            await _unitOfWork.SeatTemplates.UpdateAsync(seat);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// API 24: Kích hoạt lại ghế
        /// </summary>
        public async Task<bool> ActivateSeatAsync(int seatTemplateId)
        {
            var seat = await _unitOfWork.SeatTemplates.GetByIdAsync(seatTemplateId);
            if (seat == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy ghế với ID {seatTemplateId}");
            }

            if (seat.IsActive)
            {
                throw new InvalidOperationException("Ghế này đang hoạt động, không cần kích hoạt");
            }

            seat.IsActive = true;
            await _unitOfWork.SeatTemplates.UpdateAsync(seat);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// Lấy ghế theo hàng
        /// </summary>
        public async Task<List<SeatTemplateDto>> GetSeatsByRowAsync(int roomId, string seatRow)
        {
            var seats = await _unitOfWork.SeatTemplates.GetByRowAsync(roomId, seatRow);

            return seats.Select(s => new SeatTemplateDto
            {
                SeatTemplateId = s.SeatTemplateId,
                RoomId = s.RoomId,
                SeatRow = s.SeatRow,
                SeatNumber = s.SeatNumber,
                SeatLabel = $"{s.SeatRow}{s.SeatNumber}",
                SeatTypeId = s.SeatTypeId,
                SeatTypeName = s.SeatType?.TypeName ?? string.Empty,
                ExtraPrice = s.SeatType?.ExtraPrice ?? 0,
                ColorCode = s.SeatType?.ColorCode,
                Icon = s.SeatType?.Icon,
                IsActive = s.IsActive,
                PositionX = s.PositionX,
                PositionY = s.PositionY
            }).ToList();
        }

        /// <summary>
        /// Lấy ghế theo loại
        /// </summary>
        public async Task<List<SeatTemplateDto>> GetSeatsBySeatTypeAsync(int roomId, int seatTypeId)
        {
            var seats = await _unitOfWork.SeatTemplates.GetBySeatTypeAsync(roomId, seatTypeId);

            return seats.Select(s => new SeatTemplateDto
            {
                SeatTemplateId = s.SeatTemplateId,
                RoomId = s.RoomId,
                SeatRow = s.SeatRow,
                SeatNumber = s.SeatNumber,
                SeatLabel = $"{s.SeatRow}{s.SeatNumber}",
                SeatTypeId = s.SeatTypeId,
                SeatTypeName = s.SeatType?.TypeName ?? string.Empty,
                ExtraPrice = s.SeatType?.ExtraPrice ?? 0,
                ColorCode = s.SeatType?.ColorCode,
                Icon = s.SeatType?.Icon,
                IsActive = s.IsActive,
                PositionX = s.PositionX,
                PositionY = s.PositionY
            }).ToList();
        }

        // ===== INTERNAL APIs =====

        /// <summary>
        /// Tạo ghế tự động cho phòng mới
        /// </summary>
        public async Task<bool> GenerateSeatsForRoomAsync(
            int roomId,
            int rowCount,
            int seatsPerRow,
            int defaultSeatTypeId)
        {
            var seatTemplates = new List<SeatTemplate>();

            // Tạo ghế từ hàng A, B, C... đến Z
            for (int row = 0; row < rowCount; row++)
            {
                string rowLetter = ((char)('A' + row)).ToString();

                for (int seatNum = 1; seatNum <= seatsPerRow; seatNum++)
                {
                    seatTemplates.Add(new SeatTemplate
                    {
                        RoomId = roomId,
                        SeatRow = rowLetter,
                        SeatNumber = seatNum,
                        SeatTypeId = defaultSeatTypeId,
                        IsActive = true,
                        PositionX = seatNum,
                        PositionY = row + 1
                    });
                }
            }

            await _unitOfWork.SeatTemplates.BulkCreateAsync(seatTemplates);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        /// <summary>
        /// Đếm số ghế active của phòng
        /// </summary>
        public async Task<int> CountActiveSeatsAsync(int roomId)
        {
            return await _unitOfWork.SeatTemplates.CountActiveSeatsByRoomIdAsync(roomId);
        }
    }
}