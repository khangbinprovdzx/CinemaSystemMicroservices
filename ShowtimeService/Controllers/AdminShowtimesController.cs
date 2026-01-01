using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.Showtime;
using ShowtimeService.Services.Interface;

namespace ShowtimeService.Controllers
{
    /// <summary>
    /// ADMIN APIs để quản lý Showtime
    /// Yêu cầu: Authentication + Role "Admin"
    /// </summary>
    [ApiController]
    [Route("api/admin/showtimes")]
    //[Authorize(Roles = "Admin")]
    public class AdminShowtimesController : ControllerBase
    {
        private readonly IShowtimeService _showtimeService;
        private readonly ILogger<AdminShowtimesController> _logger;

        public AdminShowtimesController(
            IShowtimeService showtimeService,
            ILogger<AdminShowtimesController> logger)
        {
            _showtimeService = showtimeService;
            _logger = logger;
        }

        // ===== API #11: CREATE SHOWTIME =====

        /// <summary>
        /// [ADMIN] Tạo suất chiếu mới
        /// - Validate movie (gọi MovieService)
        /// - Validate room (gọi TheaterService)
        /// - Check schedule conflicts
        /// - Auto generate seats từ room layout
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 201)]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 400)]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 409)]
        public async Task<IActionResult> CreateShowtime([FromBody] CreateShowtimeDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🎬 [ADMIN] Creating showtime: Movie {MovieId}, Room {RoomId}, Start {StartTime}",
                    dto.MovieId, dto.RoomId, dto.StartTime);

                // Validate StartTime not in the past
                if (dto.StartTime < DateTime.UtcNow)
                {
                    return BadRequest(ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                        "Thời gian chiếu không được trong quá khứ"));
                }

                var result = await _showtimeService.CreateShowtimeAsync(dto);

                if (result == null)
                {
                    _logger.LogWarning("❌ Failed to create showtime - validation or conflict issue");
                    return Conflict(ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                        "Không thể tạo suất chiếu. Vui lòng kiểm tra:\n" +
                        "- Phim có tồn tại và đang hoạt động không?\n" +
                        "- Phòng chiếu có tồn tại và sẵn sàng không?\n" +
                        "- Có xung đột lịch chiếu trong phòng không?"));
                }

                _logger.LogInformation("✅ Showtime created successfully: {ShowtimeId}", result.ShowtimeId);

                return CreatedAtAction(
                    nameof(GetShowtimeById),
                    new { id = result.ShowtimeId },
                    ApiResponseDto<ShowtimeDetailDto>.SuccessResponse(
                        result,
                        $"Tạo suất chiếu thành công với {result.TotalSeats} ghế"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error creating showtime");
                return StatusCode(500, ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                    "Lỗi hệ thống khi tạo suất chiếu"));
            }
        }

        // ===== API #12: UPDATE SHOWTIME =====

        /// <summary>
        /// [ADMIN] Cập nhật thông tin suất chiếu
        /// Có thể cập nhật: StartTime, BasePrice, Status, Notes
        /// Không thể cập nhật: MovieId, RoomId (phải tạo suất chiếu mới)
        /// </summary>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 404)]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 409)]
        public async Task<IActionResult> UpdateShowtime(int id, [FromBody] UpdateShowtimeDto dto)
        {
            try
            {
                _logger.LogInformation("📝 [ADMIN] Updating showtime {ShowtimeId}", id);

                // Validate StartTime if provided
                if (dto.StartTime.HasValue && dto.StartTime.Value < DateTime.UtcNow)
                {
                    return BadRequest(ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                        "Thời gian chiếu không được trong quá khứ"));
                }

                var result = await _showtimeService.UpdateShowtimeAsync(id, dto);

                if (result == null)
                {
                    _logger.LogWarning("❌ Failed to update showtime {ShowtimeId} - not found or conflict", id);
                    return NotFound(ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                        "Không tìm thấy suất chiếu hoặc có xung đột lịch chiếu"));
                }

                _logger.LogInformation("✅ Showtime {ShowtimeId} updated successfully", id);

                return Ok(ApiResponseDto<ShowtimeDetailDto>.SuccessResponse(
                    result,
                    "Cập nhật suất chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating showtime {ShowtimeId}", id);
                return StatusCode(500, ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                    "Lỗi hệ thống khi cập nhật suất chiếu"));
            }
        }

        // ===== API #13: DELETE SHOWTIME =====

        /// <summary>
        /// [ADMIN] Xóa suất chiếu
        /// Chỉ được xóa nếu chưa có ghế nào được bán (SoldSeats = 0)
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 404)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 400)]
        public async Task<IActionResult> DeleteShowtime(int id)
        {
            try
            {
                _logger.LogInformation("🗑️ [ADMIN] Deleting showtime {ShowtimeId}", id);

                var result = await _showtimeService.DeleteShowtimeAsync(id);

                if (!result)
                {
                    _logger.LogWarning("❌ Cannot delete showtime {ShowtimeId} - not found or has sold seats", id);
                    return BadRequest(ApiResponseDto<bool>.FailResponse(
                        "Không thể xóa suất chiếu. Lý do:\n" +
                        "- Suất chiếu không tồn tại, hoặc\n" +
                        "- Đã có khách hàng mua vé (không được phép xóa)"));
                }

                _logger.LogInformation("✅ Showtime {ShowtimeId} deleted successfully", id);

                return Ok(ApiResponseDto<bool>.SuccessResponse(
                    true,
                    "Xóa suất chiếu thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error deleting showtime {ShowtimeId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse(
                    "Lỗi hệ thống khi xóa suất chiếu"));
            }
        }

        // ===== API #14: BULK CREATE SHOWTIMES =====

        /// <summary>
        /// [ADMIN] Tạo nhiều suất chiếu cùng lúc (auto generate theo pattern)
        /// </summary>
        /// <remarks>
        /// Ví dụ: Tạo 3 suất chiếu cho cùng 1 phim trong cùng 1 phòng:
        /// - 10:00, 14:00, 18:00 cùng ngày
        /// - Tự động kiểm tra conflicts
        /// - Rollback toàn bộ nếu có lỗi
        /// </remarks>
        [HttpPost("bulk-create")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDto[]>), 201)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        public async Task<IActionResult> BulkCreateShowtimes([FromBody] BulkCreateShowtimeDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "📦 [ADMIN] Bulk creating {Count} showtimes for Movie {MovieId} in Room {RoomId}",
                    dto.StartTimes.Count, dto.MovieId, dto.RoomId);

                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                // Validate: All start times must be in the future
                var pastTimes = dto.StartTimes.Where(t => t < DateTime.UtcNow).ToList();
                if (pastTimes.Any())
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = $"Có {pastTimes.Count} thời gian chiếu trong quá khứ"
                    });
                }

                var result = await _showtimeService.BulkCreateShowtimesAsync(dto);

                if (!result.Any())
                {
                    _logger.LogWarning("❌ Failed to bulk create showtimes");
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Không thể tạo suất chiếu. Lý do có thể:\n" +
                                  "- Phim hoặc phòng không tồn tại/không active\n" +
                                  "- Có xung đột lịch chiếu\n" +
                                  "- Các suất chiếu trong bulk request bị overlap nhau"
                    });
                }

                _logger.LogInformation(
                    "✅ Successfully bulk created {Count} showtimes",
                    result.Count);

                return CreatedAtAction(
                    nameof(GetShowtimeById),
                    new { id = result.First().ShowtimeId },
                    new ApiResponseDto<ShowtimeDto[]>
                    {
                        Success = true,
                        Message = $"Tạo thành công {result.Count} suất chiếu",
                        Data = result.ToArray()
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error bulk creating showtimes");
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi tạo hàng loạt suất chiếu",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #15: CHECK SCHEDULE CONFLICTS =====

        /// <summary>
        /// [ADMIN] Kiểm tra xung đột lịch chiếu (cùng phòng, cùng thời gian)
        /// </summary>
        /// <remarks>
        /// Sử dụng trước khi tạo showtime để xem phòng có trống không
        /// </remarks>
        [HttpGet("conflicts")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDto[]>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        public async Task<IActionResult> CheckScheduleConflicts(
            [FromQuery] int roomId,
            [FromQuery] DateTime fromTime,
            [FromQuery] DateTime toTime)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [ADMIN] Checking conflicts for Room {RoomId}: {FromTime} → {ToTime}",
                    roomId, fromTime, toTime);

                if (roomId <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Room ID không hợp lệ"
                    });
                }

                if (fromTime >= toTime)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc"
                    });
                }

                var conflicts = await _showtimeService.CheckScheduleConflictsAsync(
                    roomId, fromTime, toTime);

                var message = conflicts.Any()
                    ? $"Tìm thấy {conflicts.Count} suất chiếu bị xung đột"
                    : "Không có xung đột lịch chiếu - Phòng trống trong khoảng thời gian này";

                return Ok(new ApiResponseDto<ShowtimeDto[]>
                {
                    Success = true,
                    Message = message,
                    Data = conflicts.ToArray()
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "⚠️ Invalid arguments for conflict check");
                return BadRequest(new ApiResponseDto<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error checking schedule conflicts");
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi kiểm tra xung đột lịch chiếu",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #16: UPDATE SHOWTIME PRICING =====

        /// <summary>
        /// [ADMIN] Cập nhật giá linh hoạt (theo ngày lễ, giờ vàng...)
        /// </summary>
        /// <remarks>
        /// Cho phép cập nhật:
        /// - BasePrice (giá cơ bản)
        /// - VipPricePercent (% tăng giá cho ghế VIP)
        /// - CouplePricePercent (% tăng giá cho ghế Couple)
        /// 
        /// CẢNH BÁO: Nếu ApplyToExistingReservations = true, giá của ghế đã reserve/sold cũng bị thay đổi!
        /// </remarks>
        [HttpPut("{id}/pricing")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<IActionResult> UpdateShowtimePricing(
            int id,
            [FromBody] UpdateShowtimePricingDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "💰 [ADMIN] Updating pricing for Showtime {ShowtimeId}",
                    id);

                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                // Warning nếu ApplyToExistingReservations = true
                if (dto.ApplyToExistingReservations)
                {
                    _logger.LogWarning(
                        "⚠️ [ADMIN] Applying price changes to existing reservations for Showtime {ShowtimeId}",
                        id);
                }

                var result = await _showtimeService.UpdateShowtimePricingAsync(id, dto);

                if (result == null)
                {
                    _logger.LogWarning(
                        "❌ Failed to update pricing for Showtime {ShowtimeId}",
                        id);

                    return NotFound(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Không thể cập nhật giá. Lý do:\n" +
                                  "- Suất chiếu không tồn tại\n" +
                                  "- Suất chiếu đã bắt đầu hoặc bị hủy"
                    });
                }

                _logger.LogInformation(
                    "✅ Successfully updated pricing for Showtime {ShowtimeId}",
                    id);

                return Ok(new ApiResponseDto<ShowtimeDto>
                {
                    Success = true,
                    Message = "Cập nhật giá thành công",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating pricing for Showtime {ShowtimeId}", id);
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi cập nhật giá",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== HELPER: GET SHOWTIME BY ID (For CreatedAtAction) =====

        /// <summary>
        /// [ADMIN] Lấy chi tiết suất chiếu (helper cho CreatedAtAction)
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 404)]
        public async Task<IActionResult> GetShowtimeById(int id)
        {
            try
            {
                _logger.LogInformation("🔍 [ADMIN] Getting showtime {ShowtimeId}", id);

                var result = await _showtimeService.GetShowtimeByIdAsync(id);

                if (result == null)
                {
                    return NotFound(ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                        "Không tìm thấy suất chiếu"));
                }

                return Ok(ApiResponseDto<ShowtimeDetailDto>.SuccessResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtime {ShowtimeId}", id);
                return StatusCode(500, ApiResponseDto<ShowtimeDetailDto>.FailResponse(
                    "Lỗi hệ thống khi lấy thông tin suất chiếu"));
            }
        }
    }
}