using Microsoft.AspNetCore.Mvc;
using TheaterService.DTOs.Cinema;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Internal;
using TheaterService.DTOs.Room;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    /// <summary>
    /// Internal APIs - Chỉ dành cho các Microservices khác gọi
    /// Không yêu cầu JWT, sử dụng API Key để xác thực
    /// </summary>
    [ApiController]
    [Route("api/internal")]
    public class InternalController : ControllerBase
    {
        private readonly IRoomService _roomService;
        private readonly ICinemaService _cinemaService;
        private readonly ILogger<InternalController> _logger;
        private readonly IConfiguration _configuration;

        public InternalController(
            IRoomService roomService,
            ICinemaService cinemaService,
            ILogger<InternalController> logger,
            IConfiguration configuration)
        {
            _roomService = roomService;
            _cinemaService = cinemaService;
            _logger = logger;
            _configuration = configuration;
        }

        /// <summary>
        /// [INTERNAL] API 25: Lấy layout đầy đủ của phòng (cho ShowtimeService tạo ShowtimeSeats)
        /// </summary>
        /// <param name="id">ID phòng chiếu</param>
        /// <returns>Layout phòng với danh sách ghế</returns>
        [HttpGet("rooms/{id}/layout")]
        public async Task<ActionResult<ApiResponseDto<RoomLayoutDto>>> GetRoomLayout(int id)
        {
            try
            {
                // ✅ Kiểm tra API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(ApiResponseDto<RoomLayoutDto>.FailResponse("API Key không hợp lệ"));
                }

                // Dùng GetRoomLayoutForAdminAsync vì internal cần xem tất cả ghế
                var layout = await _roomService.GetRoomLayoutForAdminAsync(id);

                if (layout == null)
                {
                    _logger.LogWarning("Room layout not found: {RoomId}", id);
                    return NotFound(ApiResponseDto<RoomLayoutDto>.FailResponse($"Không tìm thấy phòng với ID: {id}"));
                }

                _logger.LogInformation("Internal service retrieved room layout: {RoomId}", id);

                return Ok(ApiResponseDto<RoomLayoutDto>.SuccessResponse(
                    layout,
                    $"Lấy layout phòng '{layout.RoomName}' thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room layout for internal: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomLayoutDto>.FailResponse("Đã xảy ra lỗi khi lấy layout phòng"));
            }
        }

        /// <summary>
        /// [INTERNAL] API 26: Kiểm tra phòng có tồn tại và active không
        /// </summary>
        /// <param name="id">ID phòng chiếu</param>
        /// <returns>True nếu phòng tồn tại và active</returns>
        [HttpGet("rooms/{id}/exists")]
        public async Task<ActionResult<ApiResponseDto<bool>>> CheckRoomExists(int id)
        {
            try
            {
                // ✅ Kiểm tra API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(ApiResponseDto<bool>.FailResponse("API Key không hợp lệ"));
                }

                var isActive = await _roomService.IsRoomActiveAsync(id);

                _logger.LogInformation("Internal service checked room exists: {RoomId} = {IsActive}", id, isActive);

                return Ok(ApiResponseDto<bool>.SuccessResponse(
                    isActive,
                    isActive ? "Phòng tồn tại và đang hoạt động" : "Phòng không tồn tại hoặc đã bị vô hiệu hóa"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking room exists: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse("Đã xảy ra lỗi khi kiểm tra phòng"));
            }
        }

        /// <summary>
        /// [INTERNAL] API 27: Validate nhiều RoomIds cùng lúc
        /// </summary>
        /// <param name="request">Danh sách RoomIds cần validate</param>
        /// <returns>Kết quả validate từng phòng</returns>
        [HttpPost("rooms/validate")]
        public async Task<ActionResult<ApiResponseDto<List<RoomValidationResponseDto>>>> ValidateRooms(
            [FromBody] RoomValidationRequestDto request)
        {
            try
            {
                // ✅ Kiểm tra API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(ApiResponseDto<List<RoomValidationResponseDto>>.FailResponse("API Key không hợp lệ"));
                }

                if (request.RoomIds == null || !request.RoomIds.Any())
                {
                    return BadRequest(ApiResponseDto<List<RoomValidationResponseDto>>.FailResponse(
                        "Danh sách RoomIds không được để trống"));
                }

                var results = new List<RoomValidationResponseDto>();

                foreach (var roomId in request.RoomIds)
                {
                    var room = await _roomService.GetRoomForInternalAsync(roomId);
                    
                    if (room == null)
                    {
                        results.Add(new RoomValidationResponseDto
                        {
                            RoomId = roomId,
                            Exists = false,
                            IsActive = false,
                            TotalSeats = 0
                        });
                    }
                    else
                    {
                        results.Add(new RoomValidationResponseDto
                        {
                            RoomId = roomId,
                            Exists = true,
                            IsActive = room.IsActive,
                            TotalSeats = room.TotalSeats
                        });
                    }
                }

                _logger.LogInformation("Internal service validated {Count} rooms", request.RoomIds.Count);

                return Ok(ApiResponseDto<List<RoomValidationResponseDto>>.SuccessResponse(
                    results,
                    $"Validate {request.RoomIds.Count} phòng thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating rooms");
                return StatusCode(500, ApiResponseDto<List<RoomValidationResponseDto>>.FailResponse(
                    "Đã xảy ra lỗi khi validate phòng"));
            }
        }

        /// <summary>
        /// [INTERNAL] API 28: Lấy danh sách rạp kèm phòng (cho filter suất chiếu)
        /// </summary>
        /// <returns>Danh sách rạp với phòng</returns>
        [HttpGet("cinemas-with-rooms")]
        public async Task<ActionResult<ApiResponseDto<List<CinemaWithRoomsDto>>>> GetCinemasWithRooms()
        {
            try
            {
                // ✅ Kiểm tra API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(ApiResponseDto<List<CinemaWithRoomsDto>>.FailResponse("API Key không hợp lệ"));
                }

                var cinemas = await _cinemaService.GetCinemasWithRoomsForInternalAsync();

                _logger.LogInformation("Internal service retrieved {Count} cinemas with rooms", cinemas.Count);

                return Ok(ApiResponseDto<List<CinemaWithRoomsDto>>.SuccessResponse(
                    cinemas,
                    $"Lấy danh sách {cinemas.Count} rạp thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cinemas with rooms for internal");
                return StatusCode(500, ApiResponseDto<List<CinemaWithRoomsDto>>.FailResponse(
                    "Đã xảy ra lỗi khi lấy danh sách rạp"));
            }
        }

        /// <summary>
        /// [INTERNAL] Lấy thông tin phòng chi tiết (helper endpoint)
        /// </summary>
        [HttpGet("rooms/{id}")]
        public async Task<ActionResult<ApiResponseDto<RoomDto>>> GetRoomForInternal(int id)
        {
            try
            {
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(ApiResponseDto<RoomDto>.FailResponse("API Key không hợp lệ"));
                }

                var room = await _roomService.GetRoomForInternalAsync(id);

                if (room == null)
                    return NotFound(ApiResponseDto<RoomDto>.FailResponse($"Không tìm thấy phòng với ID: {id}"));

                _logger.LogInformation("Internal service retrieved room: {RoomId}", id);

                return Ok(ApiResponseDto<RoomDto>.SuccessResponse(room, "Lấy thông tin phòng thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting room for internal: {RoomId}", id);
                return StatusCode(500, ApiResponseDto<RoomDto>.FailResponse("Đã xảy ra lỗi khi lấy thông tin phòng"));
            }
        }

        // ===== PRIVATE HELPER METHODS =====

        /// <summary>
        /// Validate API Key từ Header
        /// </summary>
        private bool ValidateApiKey()
        {
            // Lấy API Key từ header "X-API-Key"
            var apiKey = Request.Headers["X-API-Key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogWarning("Missing X-API-Key header");
                return false;
            }

            // Lấy API Key từ appsettings.json
            var validApiKey = _configuration["InternalApiKey"];

            if (string.IsNullOrWhiteSpace(validApiKey))
            {
                _logger.LogError("InternalApiKey not configured in appsettings.json");
                return false;
            }

            // So sánh API Key
            if (apiKey != validApiKey)
            {
                _logger.LogWarning("Invalid API Key: {ApiKey}", apiKey);
                return false;
            }

            return true;
        }
    }
}