using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Seat;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    [ApiController]
    [Route("api/admin/seats")]
    //[Authorize] // Yêu cầu đăng nhập
    public class AdminSeatsController : ControllerBase
    {
        private readonly ISeatTemplateService _seatTemplateService;
        private readonly ILogger<AdminSeatsController> _logger;

        public AdminSeatsController(
            ISeatTemplateService seatTemplateService,
            ILogger<AdminSeatsController> logger)
        {
            _seatTemplateService = seatTemplateService;
            _logger = logger;
        }

        /// <summary>
        /// [ADMIN] API 21: Cập nhật 1 ghế template (đổi loại, vị trí...)
        /// </summary>
        /// <param name="id">ID ghế cần cập nhật</param>
        /// <param name="dto">Thông tin cập nhật</param>
        /// <returns>Ghế sau khi cập nhật</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<ApiResponseDto<SeatTemplateDto>>> UpdateSeatTemplate(
            int id,
            [FromBody] UpdateSeatTemplateDto dto)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to update seat without admin role",
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                if (!ModelState.IsValid)
                    return BadRequest(ApiResponseDto<SeatTemplateDto>.FailResponse("Dữ liệu không hợp lệ"));

                var seat = await _seatTemplateService.UpdateSeatTemplateAsync(id, dto);

                if (seat == null)
                    return NotFound(ApiResponseDto<SeatTemplateDto>.FailResponse($"Không tìm thấy ghế với ID: {id}"));

                _logger.LogInformation("Admin {Email} updated seat: {SeatId}",
                    User.FindFirst(ClaimTypes.Email)?.Value,
                    id);

                return Ok(ApiResponseDto<SeatTemplateDto>.SuccessResponse(
                    seat,
                    $"Cập nhật ghế {seat.SeatLabel} thành công"));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Seat or SeatType not found");
                return NotFound(ApiResponseDto<SeatTemplateDto>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating seat: {SeatId}", id);
                return StatusCode(500, ApiResponseDto<SeatTemplateDto>.FailResponse("Đã xảy ra lỗi khi cập nhật ghế"));
            }
        }

        /// <summary>
        /// [ADMIN] API 22: Cập nhật nhiều ghế cùng lúc (VD: đổi hàng F thành VIP)
        /// </summary>
        /// <param name="dto">Danh sách ID ghế và thông tin cập nhật</param>
        /// <returns>Kết quả cập nhật</returns>
        [HttpPut("bulk-update")]
        public async Task<ActionResult<ApiResponseDto<bool>>> BulkUpdateSeats([FromBody] BulkUpdateSeatsDto dto)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to bulk update seats without admin role",
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                if (!ModelState.IsValid)
                    return BadRequest(ApiResponseDto<bool>.FailResponse("Dữ liệu không hợp lệ"));

                if (dto.SeatTemplateIds == null || !dto.SeatTemplateIds.Any())
                    return BadRequest(ApiResponseDto<bool>.FailResponse("Danh sách ghế không được để trống"));

                if (!dto.NewSeatTypeId.HasValue && !dto.IsActive.HasValue)
                    return BadRequest(ApiResponseDto<bool>.FailResponse("Phải có ít nhất 1 thông tin cập nhật"));

                var result = await _seatTemplateService.BulkUpdateSeatsAsync(dto);

                _logger.LogInformation("Admin {Email} bulk updated {Count} seats",
                    User.FindFirst(ClaimTypes.Email)?.Value,
                    dto.SeatTemplateIds.Count);

                var message = dto.NewSeatTypeId.HasValue
                    ? $"Cập nhật {dto.SeatTemplateIds.Count} ghế thành công"
                    : $"Cập nhật trạng thái {dto.SeatTemplateIds.Count} ghế thành công";

                return Ok(ApiResponseDto<bool>.SuccessResponse(result, message));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "SeatType not found during bulk update");
                return NotFound(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument for bulk update");
                return BadRequest(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error bulk updating seats");
                return StatusCode(500, ApiResponseDto<bool>.FailResponse("Đã xảy ra lỗi khi cập nhật hàng loạt"));
            }
        }

        /// <summary>
        /// [ADMIN] API 23: Vô hiệu hóa ghế (bị hỏng vĩnh viễn)
        /// </summary>
        /// <param name="id">ID ghế cần vô hiệu hóa</param>
        /// <returns>Kết quả vô hiệu hóa</returns>
        [HttpPut("{id}/deactivate")]
        public async Task<ActionResult<ApiResponseDto<bool>>> DeactivateSeat(int id)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to deactivate seat without admin role",
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                var result = await _seatTemplateService.DeactivateSeatAsync(id);

                _logger.LogInformation("Admin {Email} deactivated seat: {SeatId}",
                    User.FindFirst(ClaimTypes.Email)?.Value,
                    id);

                return Ok(ApiResponseDto<bool>.SuccessResponse(result, "Vô hiệu hóa ghế thành công"));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Seat not found: {SeatId}", id);
                return NotFound(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Cannot deactivate seat: {SeatId}", id);
                return BadRequest(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating seat: {SeatId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse("Đã xảy ra lỗi khi vô hiệu hóa ghế"));
            }
        }

        /// <summary>
        /// [ADMIN] API 24: Kích hoạt lại ghế
        /// </summary>
        /// <param name="id">ID ghế cần kích hoạt</param>
        /// <returns>Kết quả kích hoạt</returns>
        [HttpPut("{id}/activate")]
        public async Task<ActionResult<ApiResponseDto<bool>>> ActivateSeat(int id)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to activate seat without admin role",
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                var result = await _seatTemplateService.ActivateSeatAsync(id);

                _logger.LogInformation("Admin {Email} activated seat: {SeatId}",
                    User.FindFirst(ClaimTypes.Email)?.Value,
                    id);

                return Ok(ApiResponseDto<bool>.SuccessResponse(result, "Kích hoạt ghế thành công"));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Seat not found: {SeatId}", id);
                return NotFound(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Cannot activate seat: {SeatId}", id);
                return BadRequest(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating seat: {SeatId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse("Đã xảy ra lỗi khi kích hoạt ghế"));
            }
        }

        /// <summary>
        /// [ADMIN] Lấy chi tiết 1 ghế (helper endpoint)
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<SeatTemplateDto>>> GetSeatById(int id)
        {
            try
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                    return Forbid();

                var seat = await _seatTemplateService.GetSeatTemplateByIdAsync(id);

                if (seat == null)
                    return NotFound(ApiResponseDto<SeatTemplateDto>.FailResponse($"Không tìm thấy ghế với ID: {id}"));

                return Ok(ApiResponseDto<SeatTemplateDto>.SuccessResponse(seat, "Lấy thông tin ghế thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting seat: {SeatId}", id);
                return StatusCode(500, ApiResponseDto<SeatTemplateDto>.FailResponse("Đã xảy ra lỗi khi lấy thông tin ghế"));
            }
        }

        /// <summary>
        /// [ADMIN] Lấy danh sách ghế theo hàng (helper endpoint)
        /// </summary>
        [HttpGet("by-row")]
        public async Task<ActionResult<ApiResponseDto<List<SeatTemplateDto>>>> GetSeatsByRow(
            [FromQuery] int roomId,
            [FromQuery] string seatRow)
        {
            try
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                    return Forbid();

                if (string.IsNullOrWhiteSpace(seatRow))
                    return BadRequest(ApiResponseDto<List<SeatTemplateDto>>.FailResponse("Hàng ghế không được để trống"));

                var seats = await _seatTemplateService.GetSeatsByRowAsync(roomId, seatRow);

                return Ok(ApiResponseDto<List<SeatTemplateDto>>.SuccessResponse(
                    seats,
                    $"Lấy danh sách ghế hàng {seatRow} thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting seats by row");
                return StatusCode(500, ApiResponseDto<List<SeatTemplateDto>>.FailResponse("Đã xảy ra lỗi"));
            }
        }
    }
}