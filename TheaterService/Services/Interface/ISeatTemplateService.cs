using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.DTOs.Seat;

namespace TheaterService.Services.Interface
{
    public interface ISeatTemplateService
    {
        // ===== ADMIN APIs =====

        /// <summary>
        /// Lấy chi tiết 1 ghế template
        /// </summary>
        Task<SeatTemplateDto?> GetSeatTemplateByIdAsync(int seatTemplateId);

        /// <summary>
        /// Lấy tất cả ghế của 1 phòng
        /// </summary>
        Task<List<SeatTemplateDto>> GetSeatTemplatesByRoomIdAsync(int roomId);

        /// <summary>
        /// Cập nhật 1 ghế template (đổi loại, vị trí...)
        /// </summary>
        Task<SeatTemplateDto?> UpdateSeatTemplateAsync(int seatTemplateId, UpdateSeatTemplateDto dto);

        /// <summary>
        /// Cập nhật nhiều ghế cùng lúc (VD: đổi hàng F thành VIP)
        /// </summary>
        Task<bool> BulkUpdateSeatsAsync(BulkUpdateSeatsDto dto);

        /// <summary>
        /// Vô hiệu hóa ghế (bị hỏng vĩnh viễn)
        /// </summary>
        Task<bool> DeactivateSeatAsync(int seatTemplateId);

        /// <summary>
        /// Kích hoạt lại ghế
        /// </summary>
        Task<bool> ActivateSeatAsync(int seatTemplateId);

        /// <summary>
        /// Lấy ghế theo hàng
        /// </summary>
        Task<List<SeatTemplateDto>> GetSeatsByRowAsync(int roomId, string seatRow);

        /// <summary>
        /// Lấy ghế theo loại
        /// </summary>
        Task<List<SeatTemplateDto>> GetSeatsBySeatTypeAsync(int roomId, int seatTypeId);

        // ===== INTERNAL APIs =====

        /// <summary>
        /// Tạo ghế tự động cho phòng mới
        /// </summary>
        Task<bool> GenerateSeatsForRoomAsync(int roomId, int rowCount, int seatsPerRow, int defaultSeatTypeId);

        /// <summary>
        /// Đếm số ghế active của phòng
        /// </summary>
        Task<int> CountActiveSeatsAsync(int roomId);
    }
}