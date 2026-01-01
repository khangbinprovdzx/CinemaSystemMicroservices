using Microsoft.AspNetCore.Mvc;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Room;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    /// <summary>
    /// Public API cho Room (không cần đăng nhập)
    /// </summary>
    [ApiController]
    [Route("api/rooms")]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;
        private readonly ILogger<RoomsController> _logger;

        public RoomsController(IRoomService roomService, ILogger<RoomsController> logger)
        {
            _roomService = roomService;
            _logger = logger;
        }

        /// <summary>
        /// 4. GET /api/rooms/{id}
        /// Lấy chi tiết 1 phòng chiếu
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 404)]
        public async Task<IActionResult> GetRoomById(int id)
        {
            try
            {
                var room = await _roomService.GetRoomByIdAsync(id);

                if (room == null)
                {
                    return NotFound(ApiResponseDto<RoomDto>.FailResponse("Không tìm thấy phòng chiếu"));
                }

                return Ok(ApiResponseDto<RoomDto>.SuccessResponse(room, "Lấy thông tin phòng chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room by id: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomDto>.FailResponse("Lỗi server khi lấy thông tin phòng chiếu"));
            }
        }

        /// <summary>
        /// 5. GET /api/rooms/{id}/layout
        /// Lấy layout ghế của phòng (template, không bao gồm trạng thái đặt chỗ)
        /// </summary>
        [HttpGet("{id}/layout")]
        [ProducesResponseType(typeof(ApiResponseDto<RoomLayoutDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<RoomLayoutDto>), 404)]
        public async Task<IActionResult> GetRoomLayout(int id)
        {
            try
            {
                var layout = await _roomService.GetRoomLayoutAsync(id);

                if (layout == null)
                {
                    return NotFound(ApiResponseDto<RoomLayoutDto>.FailResponse("Không tìm thấy phòng chiếu"));
                }

                return Ok(ApiResponseDto<RoomLayoutDto>.SuccessResponse(layout, "Lấy layout ghế thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room layout: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomLayoutDto>.FailResponse("Lỗi server khi lấy layout ghế"));
            }
        }
    }
}