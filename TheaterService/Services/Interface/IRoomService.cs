using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.DTOs.Room;
using TheaterService.DTOs.Common;

namespace TheaterService.Services.Interface
{
    public interface IRoomService
    {
        // ===== PUBLIC APIs =====

        /// <summary>
        /// Lấy chi tiết 1 phòng chiếu
        /// </summary>
        Task<RoomDto?> GetRoomByIdAsync(int roomId);

        /// <summary>
        /// Lấy layout ghế của phòng (template, không bao gồm trạng thái đặt chỗ)
        /// </summary>
        Task<RoomLayoutDto?> GetRoomLayoutAsync(int roomId);

        /// <summary>
        /// Lấy danh sách phòng theo rạp
        /// </summary>
        Task<List<RoomDto>> GetRoomsByCinemaIdAsync(int cinemaId);

        // ===== ADMIN APIs =====

        /// <summary>
        /// Tạo phòng chiếu mới (tự động tạo SeatTemplates)
        /// </summary>
        Task<RoomDto?> CreateRoomAsync(CreateRoomDto dto);

        /// <summary>
        /// Cập nhật thông tin phòng (không đổi layout)
        /// </summary>
        Task<RoomDto?> UpdateRoomAsync(int roomId, UpdateRoomDto dto);

        /// <summary>
        /// Xóa phòng (soft delete)
        /// </summary>
        Task<bool> DeleteRoomAsync(int roomId);

        /// <summary>
        /// Khôi phục phòng đã xóa
        /// </summary>
        Task<RoomDto?> RestoreRoomAsync(int roomId);

        /// <summary>
        /// Lấy layout đầy đủ của phòng (để admin quản lý)
        /// </summary>
        Task<RoomLayoutDto?> GetRoomLayoutForAdminAsync(int roomId);

        /// <summary>
        /// Lấy danh sách phòng (có phân trang)
        /// </summary>
        Task<PaginatedResultDto<RoomDto>> GetRoomsAsync(
            int pageNumber, 
            int pageSize, 
            int? cinemaId = null, 
            bool? isActive = null);

        // ===== INTERNAL APIs =====

        /// <summary>
        /// Kiểm tra phòng có tồn tại và active không
        /// </summary>
        Task<bool> IsRoomActiveAsync(int roomId);

        /// <summary>
        /// Validate nhiều RoomIds cùng lúc
        /// </summary>
        Task<Dictionary<int, bool>> ValidateRoomsAsync(List<int> roomIds);

        /// <summary>
        /// Lấy thông tin phòng cho internal service
        /// </summary>
        Task<RoomDto?> GetRoomForInternalAsync(int roomId);
    }
}