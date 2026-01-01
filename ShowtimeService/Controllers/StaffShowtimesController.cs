using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.Showtime;
using ShowtimeService.DTOs.Statistics;
using ShowtimeService.Services.Interface;

namespace ShowtimeService.Controllers
{
    /// <summary>
    /// Staff APIs - Quản lý suất chiếu cho nhân viên rạp
    /// </summary>
    [ApiController]
    [Route("api/staff/showtimes")]
    //[Authorize(Roles = "Staff,Admin")] // Chỉ Staff và Admin mới access được
    public class StaffShowtimesController : ControllerBase
    {
        private readonly IShowtimeService _showtimeService;
        private readonly ILogger<StaffShowtimesController> _logger;

        public StaffShowtimesController(
            IShowtimeService showtimeService,
            ILogger<StaffShowtimesController> logger)
        {
            _showtimeService = showtimeService;
            _logger = logger;
        }

        // ===== API #10: UPDATE SHOWTIME STATUS =====

        /// <summary>
        /// Cập nhật trạng thái suất chiếu (Active, Cancelled, Finished)
        /// </summary>
        /// <param name="id">Showtime ID</param>
        /// <param name="dto">Trạng thái mới + lý do</param>
        /// <returns>ShowtimeDto đã cập nhật</returns>
        [HttpPut("{id}/status")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<IActionResult> UpdateShowtimeStatus(
            [FromRoute] int id,
            [FromBody] UpdateShowtimeStatusDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🏷️ Staff updating Showtime {ShowtimeId} status to {Status}",
                    id, dto.Status);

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

                var result = await _showtimeService.UpdateShowtimeStatusAsync(id, dto);

                if (result == null)
                {
                    return NotFound(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Không tìm thấy suất chiếu hoặc không thể cập nhật trạng thái"
                    });
                }

                return Ok(new ApiResponseDto<ShowtimeDto>
                {
                    Success = true,
                    Message = $"Cập nhật trạng thái suất chiếu thành công: {dto.Status}",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating Showtime {ShowtimeId} status", id);
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi cập nhật trạng thái",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #9: GET OCCUPANCY RATES =====

        /// <summary>
        /// Xem tỷ lệ lấp đầy suất chiếu theo cinema/ngày
        /// </summary>
        /// <param name="cinemaId">ID rạp (optional, null = tất cả rạp)</param>
        /// <param name="date">Ngày (optional, null = hôm nay)</param>
        /// <returns>Danh sách tỷ lệ lấp đầy</returns>
        [HttpGet("occupancy")]
        [ProducesResponseType(typeof(ApiResponseDto<List<OccupancyDto>>), 200)]
        public async Task<IActionResult> GetOccupancyRates(
            [FromQuery] int? cinemaId = null,
            [FromQuery] DateTime? date = null)
        {
            try
            {
                _logger.LogInformation(
                    "📊 Getting occupancy rates (Cinema: {CinemaId}, Date: {Date})",
                    cinemaId?.ToString() ?? "All",
                    date?.ToString("yyyy-MM-dd") ?? "Today");

                var result = await _showtimeService.GetOccupancyRatesAsync(cinemaId, date);

                var targetDate = date ?? DateTime.UtcNow.Date;
                var message = result.Any()
                    ? $"Tìm thấy {result.Count} suất chiếu ngày {targetDate:dd/MM/yyyy}"
                    : $"Không có suất chiếu nào ngày {targetDate:dd/MM/yyyy}";

                return Ok(new ApiResponseDto<List<OccupancyDto>>
                {
                    Success = true,
                    Message = message,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting occupancy rates");
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy thống kê lấp đầy",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #8: GET STATISTICS =====

        /// <summary>
        /// Thống kê suất chiếu theo khoảng thời gian
        /// </summary>
        /// <param name="fromDate">Từ ngày (mặc định: 7 ngày trước)</param>
        /// <param name="toDate">Đến ngày (mặc định: hôm nay)</param>
        /// <returns>Thống kê tổng quan</returns>
        [HttpGet("statistics")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeStatisticsDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        public async Task<IActionResult> GetShowtimeStatistics(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            try
            {
                // Default: 7 ngày trước đến hôm nay
                var from = fromDate ?? DateTime.UtcNow.Date.AddDays(-7);
                var to = toDate ?? DateTime.UtcNow.Date.AddDays(1).AddSeconds(-1); // End of today

                _logger.LogInformation(
                    "📈 Getting statistics from {FromDate} to {ToDate}",
                    from.ToString("yyyy-MM-dd"), to.ToString("yyyy-MM-dd"));

                // Validate
                if (from > to)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc"
                    });
                }

                var result = await _showtimeService.GetShowtimeStatisticsAsync(from, to);

                return Ok(new ApiResponseDto<ShowtimeStatisticsDto>
                {
                    Success = true,
                    Message = $"Thống kê từ {from:dd/MM/yyyy} đến {to:dd/MM/yyyy}",
                    Data = result
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "⚠️ Invalid arguments for statistics");
                return BadRequest(new ApiResponseDto<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtime statistics");
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy thống kê",
                    Errors = new List<string> { ex.Message }
                });
            }
        }
    }
}