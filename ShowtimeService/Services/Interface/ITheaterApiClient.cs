using System.Collections.Generic;
using System.Threading.Tasks;
using ShowtimeService.DTOs.External;

namespace ShowtimeService.Services.Interface
{
    /// <summary>
    /// HTTP Client gọi TheaterService
    /// </summary>
    public interface ITheaterApiClient
    {
        /// <summary>
        /// Lấy thông tin phòng từ TheaterService
        /// </summary>
        Task<RoomInfoDto?> GetRoomInfoAsync(int roomId);

        /// <summary>
        /// Lấy layout ghế từ TheaterService
        /// </summary>
        Task<SeatLayoutDto?> GetRoomLayoutAsync(int roomId);

        /// <summary>
        /// Validate phòng có tồn tại và active không
        /// </summary>
        Task<bool> ValidateRoomAsync(int roomId);

        /// <summary>
        /// Validate nhiều phòng cùng lúc
        /// </summary>
        Task<Dictionary<int, bool>> ValidateRoomsAsync(List<int> roomIds);
    }
}