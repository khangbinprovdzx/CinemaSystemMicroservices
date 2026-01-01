using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Room;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    /// <summary>
    /// Admin API cho quản lý Room
    /// </summary>
    [ApiController]
    [Route("api/admin/rooms")]
    //[Authorize(Roles = "Admin")]
    public class AdminRoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;
        private readonly ILogger<AdminRoomsController> _logger;

        public AdminRoomsController(IRoomService roomService, ILogger<AdminRoomsController> logger)
        {
            _roomService = roomService;
            _logger = logger;
        }

        /// <summary>
        /// 12. POST /api/admin/rooms
        /// Tạo phòng chiếu mới (tự động tạo SeatTemplates)
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 201)]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 400)]
        public async Task<IActionResult> CreateRoom([FromBody] CreateRoomDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ApiResponseDto<RoomDto>.FailResponse("Dữ liệu không hợp lệ"));

                var room = await _roomService.CreateRoomAsync(dto);

                if (room == null)
                    return BadRequest(ApiResponseDto<RoomDto>.FailResponse("Không thể tạo phòng. Kiểm tra lại thông tin."));

                return CreatedAtAction(
                    nameof(GetRoomLayoutForAdmin),
                    new { id = room.RoomId },
                    ApiResponseDto<RoomDto>.SuccessResponse(room, "Tạo phòng chiếu thành công"));
            }
            catch (ValidationException vex)
            {
                _logger.LogWarning(vex, "Validation failed");
                return BadRequest(ApiResponseDto<RoomDto>.FailResponse(vex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating room");
                return StatusCode(500, ApiResponseDto<RoomDto>.FailResponse("Lỗi server khi tạo phòng chiếu"));
            }
        }

        /// <summary>
        /// 13. PUT /api/admin/rooms/{id}
        /// Cập nhật thông tin phòng (không đổi layout)
        /// </summary>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 404)]
        public async Task<IActionResult> UpdateRoom(int id, [FromBody] UpdateRoomDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<RoomDto>.FailResponse("Dữ liệu không hợp lệ"));
                }

                var room = await _roomService.UpdateRoomAsync(id, dto);

                if (room == null)
                {
                    return NotFound(ApiResponseDto<RoomDto>.FailResponse(
                        "Không tìm thấy phòng chiếu hoặc tên phòng đã tồn tại"));
                }

                return Ok(ApiResponseDto<RoomDto>.SuccessResponse(room, "Cập nhật phòng chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating room: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomDto>.FailResponse("Lỗi server khi cập nhật phòng chiếu"));
            }
        }

        /// <summary>
        /// 14. DELETE /api/admin/rooms/{id}
        /// Xóa phòng (soft delete)
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 404)]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            try
            {
                var result = await _roomService.DeleteRoomAsync(id);

                if (!result)
                {
                    return NotFound(ApiResponseDto<bool>.FailResponse("Không tìm thấy phòng chiếu"));
                }

                return Ok(ApiResponseDto<bool>.SuccessResponse(true, "Xóa phòng chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting room: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse("Lỗi server khi xóa phòng chiếu"));
            }
        }

        /// <summary>
        /// 15. POST /api/admin/rooms/{id}/restore
        /// Khôi phục phòng đã xóa
        /// </summary>
        [HttpPost("{id}/restore")]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<RoomDto>), 404)]
        public async Task<IActionResult> RestoreRoom(int id)
        {
            try
            {
                var room = await _roomService.RestoreRoomAsync(id);

                if (room == null)
                {
                    return NotFound(ApiResponseDto<RoomDto>.FailResponse("Không tìm thấy phòng chiếu"));
                }

                return Ok(ApiResponseDto<RoomDto>.SuccessResponse(room, "Khôi phục phòng chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring room: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomDto>.FailResponse("Lỗi server khi khôi phục phòng chiếu"));
            }
        }

        /// <summary>
        /// 16. GET /api/admin/rooms/{id}/layout
        /// Lấy layout đầy đủ của phòng (để admin quản lý, bao gồm cả ghế inactive)
        /// </summary>
        [HttpGet("{id}/layout")]
        [ProducesResponseType(typeof(ApiResponseDto<RoomLayoutDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<RoomLayoutDto>), 404)]
        public async Task<IActionResult> GetRoomLayoutForAdmin(int id)
        {
            try
            {
                var layout = await _roomService.GetRoomLayoutForAdminAsync(id);

                if (layout == null)
                {
                    return NotFound(ApiResponseDto<RoomLayoutDto>.FailResponse("Không tìm thấy phòng chiếu"));
                }

                return Ok(ApiResponseDto<RoomLayoutDto>.SuccessResponse(layout, "Lấy layout ghế thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room layout for admin: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomLayoutDto>.FailResponse("Lỗi server khi lấy layout ghế"));
            }
        }

        /// <summary>
        /// GET /api/admin/rooms (Bonus: Lấy danh sách phòng có phân trang)
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<RoomDto>>), 200)]
        public async Task<IActionResult> GetRooms(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] int? cinemaId = null,
            [FromQuery] bool? isActive = null)
        {
            try
            {
                var result = await _roomService.GetRoomsAsync(pageNumber, pageSize, cinemaId, isActive);
                return Ok(ApiResponseDto<PaginatedResultDto<RoomDto>>.SuccessResponse(
                    result, "Lấy danh sách phòng chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting rooms");
                return StatusCode(500, ApiResponseDto<PaginatedResultDto<RoomDto>>.FailResponse(
                    "Lỗi server khi lấy danh sách phòng chiếu"));
            }
        }
    }
}