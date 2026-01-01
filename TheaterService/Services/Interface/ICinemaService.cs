using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.DTOs.Cinema;
using TheaterService.DTOs.Common;

namespace TheaterService.Services.Interface
{
    public interface ICinemaService
    {
        // ===== PUBLIC APIs =====
        
        /// <summary>
        /// Lấy danh sách rạp chiếu phim (có phân trang, filter)
        /// </summary>
        Task<PaginatedResultDto<CinemaDto>> GetCinemasAsync(
            int pageNumber, 
            int pageSize, 
            string? search = null, 
            bool? isActive = null);

        /// <summary>
        /// Lấy chi tiết 1 rạp
        /// </summary>
        Task<CinemaDto?> GetCinemaByIdAsync(int cinemaId);

        /// <summary>
        /// Lấy danh sách phòng của 1 rạp
        /// </summary>
        Task<CinemaWithRoomsDto?> GetCinemaWithRoomsAsync(int cinemaId);

        // ===== ADMIN APIs =====

        /// <summary>
        /// Tạo rạp chiếu phim mới
        /// </summary>
        Task<CinemaDto?> CreateCinemaAsync(CreateCinemaDto dto);

        /// <summary>
        /// Cập nhật thông tin rạp
        /// </summary>
        Task<CinemaDto?> UpdateCinemaAsync(int cinemaId, UpdateCinemaDto dto);

        /// <summary>
        /// Xóa rạp (soft delete)
        /// </summary>
        Task<bool> DeleteCinemaAsync(int cinemaId);

        /// <summary>
        /// Khôi phục rạp đã xóa
        /// </summary>
        Task<CinemaDto?> RestoreCinemaAsync(int cinemaId);

        /// <summary>
        /// Lấy tất cả rạp (bao gồm cả đã xóa) - Admin only
        /// </summary>
        Task<PaginatedResultDto<CinemaDto>> GetAllCinemasForAdminAsync(
            int pageNumber, 
            int pageSize, 
            bool? isActive = null);

        // ===== INTERNAL APIs =====

        /// <summary>
        /// Lấy danh sách rạp kèm phòng (cho filter suất chiếu)
        /// </summary>
        Task<List<CinemaWithRoomsDto>> GetCinemasWithRoomsForInternalAsync();

        /// <summary>
        /// Kiểm tra rạp có tồn tại và active không
        /// </summary>
        Task<bool> IsCinemaActiveAsync(int cinemaId);
    }
}