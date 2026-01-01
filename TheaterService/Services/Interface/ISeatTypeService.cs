using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.DTOs.SeatType;

namespace TheaterService.Services.Interface
{
    public interface ISeatTypeService
    {
        // ===== PUBLIC APIs =====

        /// <summary>
        /// Lấy tất cả loại ghế (để hiển thị chú thích màu)
        /// </summary>
        Task<List<SeatTypeDto>> GetAllSeatTypesAsync();

        /// <summary>
        /// Lấy chi tiết 1 loại ghế
        /// </summary>
        Task<SeatTypeDto?> GetSeatTypeByIdAsync(int seatTypeId);

        // ===== ADMIN APIs =====

        /// <summary>
        /// Tạo loại ghế mới (Normal, VIP, Couple...)
        /// </summary>
        Task<SeatTypeDto?> CreateSeatTypeAsync(CreateSeatTypeDto dto);

        /// <summary>
        /// Cập nhật loại ghế (tên, giá, màu...)
        /// </summary>
        Task<SeatTypeDto?> UpdateSeatTypeAsync(int seatTypeId, UpdateSeatTypeDto dto);

        /// <summary>
        /// Xóa loại ghế (nếu không còn ghế nào dùng)
        /// </summary>
        Task<bool> DeleteSeatTypeAsync(int seatTypeId);

        /// <summary>
        /// Kiểm tra loại ghế có đang được sử dụng không
        /// </summary>
        Task<bool> IsSeatTypeInUseAsync(int seatTypeId);

        /// <summary>
        /// Đếm số ghế đang dùng loại này
        /// </summary>
        Task<int> CountSeatsUsingSeatTypeAsync(int seatTypeId);

        /// <summary>
        /// Lấy loại ghế theo tên
        /// </summary>
        Task<SeatTypeDto?> GetSeatTypeByNameAsync(string typeName);
    }
}
