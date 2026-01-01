using Microsoft.AspNetCore.Mvc;
using BookingService.Services.Interface;
using BookingService.DTOs.External;
using BookingService.Helpers;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using Microsoft.Extensions.Logging;

namespace BookingService.Controllers
{
    /// <summary>
    /// 🧪 TEST CONTROLLER - Dùng để test ShowtimeApiClient
    /// ⚠️ XÓA CONTROLLER NÀY KHI DEPLOY PRODUCTION
    /// 
    /// Truy cập Swagger tại: http://localhost:5XXX/swagger
    /// Test các endpoint này để verify kết nối với ShowtimeService
    /// </summary>
    [ApiController]
    [Route("api/test")]
    //[ApiExplorerSettings(GroupName = "🧪 Testing APIs")]
    public class TestShowtimeApiController : ControllerBase
    {
        private readonly IShowtimeApiClient _showtimeClient;
        private readonly ILogger<TestShowtimeApiController> _logger;

        public TestShowtimeApiController(
            IShowtimeApiClient showtimeClient,
            ILogger<TestShowtimeApiController> logger)
        {
            _showtimeClient = showtimeClient;
            _logger = logger;
        }

        // ===== TEST 1: VALIDATE SHOWTIME (INTERNAL API) =====

        /// <summary>
        /// [TEST] Validate Showtime - Internal API (dùng X-Api-Key)
        /// </summary>
        /// <param name="showtimeId">Showtime ID cần validate (VD: 1)</param>
        [HttpGet("validate-showtime/{showtimeId}")]
        [ProducesResponseType(typeof(ShowtimeValidationDto), 200)]
        public async Task<IActionResult> TestValidateShowtime(int showtimeId)
        {
            try
            {
                _logger.LogInformation("🧪 [TEST] Validating Showtime {ShowtimeId}", showtimeId);

                var result = await _showtimeClient.ValidateShowtimeAsync(showtimeId);

                if (!result.IsValid)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "Showtime không hợp lệ",
                        data = result
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "✅ Showtime hợp lệ",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 2: CHECK SEAT AVAILABILITY (INTERNAL API) =====

        /// <summary>
        /// [TEST] Check Seat Availability - Internal API
        /// </summary>
        /// <param name="showtimeId">Showtime ID (VD: 1)</param>
        /// <param name="seatIds">Danh sách Seat IDs (VD: 1,2,3)</param>
        [HttpGet("check-seats/{showtimeId}")]
        [ProducesResponseType(typeof(SeatAvailabilityDto), 200)]
        public async Task<IActionResult> TestCheckSeats(
            int showtimeId,
            [FromQuery] List<int> seatIds)
        {
            try
            {
                _logger.LogInformation(
                    "🧪 [TEST] Checking {Count} seats in Showtime {ShowtimeId}",
                    seatIds.Count, showtimeId);

                if (!seatIds.Any())
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Vui lòng cung cấp danh sách seatIds (VD: ?seatIds=1&seatIds=2&seatIds=3)"
                    });
                }

                var result = await _showtimeClient.CheckSeatAvailabilityAsync(showtimeId, seatIds);

                return Ok(new
                {
                    success = true,
                    message = result.AllSeatsAvailable
                        ? "✅ Tất cả ghế đều available"
                        : $"⚠️ {result.UnavailableSeatIds.Count} ghế không available",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 3: RESERVE SEATS (PUBLIC API - CẦN JWT) =====

        /// <summary>
        /// [TEST] Reserve Seats - Public API (cần JWT token)
        /// ⚠️ Phải có JWT token trong header: Authorization: Bearer {token}
        /// </summary>
        /// <param name="showtimeId">Showtime ID</param>
        /// <param name="dto">Request body</param>
        [HttpPost("reserve-seats/{showtimeId}")]
        [ProducesResponseType(typeof(ReservationResponseDto), 200)]
        public async Task<IActionResult> TestReserveSeats(
            int showtimeId,
            [FromBody] ReserveSeatsRequestDto dto)
        {
            try
            {
                // Lấy JWT token từ header
                var jwtToken = JwtHelper.GetJwtToken(HttpContext);
                var userId = JwtHelper.GetUserId(HttpContext);

                if (string.IsNullOrEmpty(jwtToken))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "❌ Thiếu JWT token. Vui lòng thêm header: Authorization: Bearer {token}"
                    });
                }

                _logger.LogInformation(
                    "🧪 [TEST] User {UserId} reserving {Count} seats",
                    userId, dto.SeatIds.Count);

                var result = await _showtimeClient.ReserveSeatsAsync(
                    showtimeId,
                    dto,
                    userId!,
                    jwtToken);

                if (result == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "❌ Không thể reserve seats (ghế có thể đã được giữ)"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "✅ Reserve seats thành công",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 4: RELEASE SEATS (PUBLIC API - CẦN JWT) =====

        /// <summary>
        /// [TEST] Release Seats - Public API (cần JWT token)
        /// </summary>
        [HttpPost("release-seats/{showtimeId}")]
        public async Task<IActionResult> TestReleaseSeats(
            int showtimeId,
            [FromBody] ReleaseSeatsRequestDto dto)
        {
            try
            {
                var jwtToken = JwtHelper.GetJwtToken(HttpContext);
                var userId = JwtHelper.GetUserId(HttpContext);

                if (string.IsNullOrEmpty(jwtToken))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "❌ Thiếu JWT token"
                    });
                }

                _logger.LogInformation(
                    "🧪 [TEST] User {UserId} releasing {Count} seats",
                    userId, dto.SeatIds.Count);

                var result = await _showtimeClient.ReleaseSeatsAsync(
                    showtimeId,
                    dto,
                    userId!,
                    jwtToken);

                if (!result)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "❌ Không thể release seats"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "✅ Release seats thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 5: CONFIRM BOOKING (INTERNAL API) =====

        /// <summary>
        /// [TEST] Confirm Booking - Internal API
        /// </summary>
        [HttpPost("confirm-booking/{showtimeId}")]
        public async Task<IActionResult> TestConfirmBooking(
            int showtimeId,
            [FromBody] ConfirmBookingRequestDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🧪 [TEST] Confirming Booking {BookingId}",
                    dto.BookingId);

                var result = await _showtimeClient.ConfirmBookingAsync(showtimeId, dto);

                if (!result)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "❌ Không thể confirm booking"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "✅ Confirm booking thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 6: CANCEL BOOKING (INTERNAL API) =====

        /// <summary>
        /// [TEST] Cancel Booking - Internal API
        /// </summary>
        [HttpPost("cancel-booking/{showtimeId}")]
        public async Task<IActionResult> TestCancelBooking(
            int showtimeId,
            [FromBody] CancelBookingRequestDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🧪 [TEST] Canceling Booking {BookingId}",
                    dto.BookingId);

                var result = await _showtimeClient.CancelBookingAsync(showtimeId, dto);

                if (!result)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "❌ Không thể cancel booking"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "✅ Cancel booking thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 7: GET SHOWTIME INFO (PUBLIC API) =====

        /// <summary>
        /// [TEST] Get Showtime Info - Public API (không cần JWT)
        /// </summary>
        [HttpGet("showtime-info/{showtimeId}")]
        [ProducesResponseType(typeof(ShowtimeInfoDto), 200)]
        public async Task<IActionResult> TestGetShowtimeInfo(int showtimeId)
        {
            try
            {
                _logger.LogInformation("🧪 [TEST] Getting Showtime info {ShowtimeId}", showtimeId);

                var result = await _showtimeClient.GetShowtimeInfoAsync(showtimeId);

                if (result == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "❌ Không tìm thấy showtime"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "✅ Lấy thông tin showtime thành công",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi khi gọi ShowtimeService",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 8: FULL WORKFLOW =====

        /// <summary>
        /// [TEST] Full Booking Workflow (cần JWT)
        /// Bước 1: Validate Showtime
        /// Bước 2: Check Seats
        /// Bước 3: Reserve Seats
        /// </summary>
        [HttpPost("full-workflow/{showtimeId}")]
        public async Task<IActionResult> TestFullWorkflow(
            int showtimeId,
            [FromBody] List<int> seatIds)
        {
            try
            {
                var jwtToken = JwtHelper.GetJwtToken(HttpContext);
                var userId = JwtHelper.GetUserId(HttpContext);

                if (string.IsNullOrEmpty(jwtToken))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "❌ Thiếu JWT token"
                    });
                }

                var logs = new List<string>();

                // STEP 1: Validate Showtime
                logs.Add("📌 STEP 1: Validating showtime...");
                var validation = await _showtimeClient.ValidateShowtimeAsync(showtimeId);
                
                if (!validation.IsValid)
                {
                    logs.Add($"❌ FAILED: {validation.ErrorMessage}");
                    return BadRequest(new
                    {
                        success = false,
                        message = "Validation failed",
                        logs
                    });
                }
                
                logs.Add($"✅ Valid: {validation.MovieTitle} at {validation.CinemaName}");

                // STEP 2: Check Availability
                logs.Add("📌 STEP 2: Checking seat availability...");
                var availability = await _showtimeClient.CheckSeatAvailabilityAsync(showtimeId, seatIds);
                
                if (!availability.AllSeatsAvailable)
                {
                    logs.Add($"❌ {availability.UnavailableSeatIds.Count} seats unavailable");
                    return BadRequest(new
                    {
                        success = false,
                        message = "Some seats unavailable",
                        logs,
                        data = availability
                    });
                }
                
                logs.Add($"✅ All {seatIds.Count} seats available");

                // STEP 3: Reserve Seats
                logs.Add("📌 STEP 3: Reserving seats...");
                var reservation = await _showtimeClient.ReserveSeatsAsync(
                    showtimeId,
                    new ReserveSeatsRequestDto { SeatIds = seatIds, ReservationMinutes = 10 },
                    userId!,
                    jwtToken);

                if (reservation == null)
                {
                    logs.Add("❌ Failed to reserve seats");
                    return BadRequest(new
                    {
                        success = false,
                        message = "Reservation failed",
                        logs
                    });
                }

                logs.Add($"✅ Reserved {seatIds.Count} seats (Total: {reservation.TotalPrice}đ)");
                logs.Add($"⏰ Valid until: {reservation.ReservedUntil:HH:mm:ss}");

                return Ok(new
                {
                    success = true,
                    message = "✅ Full workflow completed successfully",
                    logs,
                    data = reservation
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Full workflow test failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi trong workflow",
                    error = ex.Message
                });
            }
        }

        // ===== TEST 9: HEALTH CHECK =====

        /// <summary>
        /// [TEST] Health Check - Kiểm tra BookingService có kết nối được ShowtimeService không
        /// </summary>
        [HttpGet("health")]
        public async Task<IActionResult> TestHealthCheck()
        {
            try
            {
                _logger.LogInformation("🧪 [TEST] Running health check...");

                // Thử validate một showtime bất kỳ
                var result = await _showtimeClient.ValidateShowtimeAsync(1);

                // Nếu không throw exception => kết nối OK
                return Ok(new
                {
                    success = true,
                    message = "✅ BookingService → ShowtimeService connection OK",
                    timestamp = DateTime.UtcNow,
                    showtimeServiceUrl = "http://localhost:5161",
                    testResult = result.IsValid ? "Showtime #1 exists" : "Showtime #1 not found (but connection OK)"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Health check failed");
                return StatusCode(500, new
                {
                    success = false,
                    message = "❌ Cannot connect to ShowtimeService",
                    error = ex.Message,
                    suggestion = "Kiểm tra xem ShowtimeService có đang chạy không (http://localhost:5161)"
                });
            }
        }
    }
}