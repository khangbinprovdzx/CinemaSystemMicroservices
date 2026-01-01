using Microsoft.AspNetCore.Mvc;
using BookingService.DTOs.Internal;
using BookingService.Services.Interface;

namespace BookingService.Controllers
{
    /// <summary>
    /// Internal APIs cho inter-service communication
    /// Authentication: X-Api-Key header
    /// </summary>
    [ApiController]
    [Route("api/internal/bookings")]
    [ApiExplorerSettings(GroupName = "internal")] // Tách group trong Swagger
    public class InternalBookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly ILogger<InternalBookingController> _logger;
        private readonly IConfiguration _configuration;

        public InternalBookingController(
            IBookingService bookingService,
            ILogger<InternalBookingController> logger,
            IConfiguration configuration)
        {
            _bookingService = bookingService;
            _logger = logger;
            _configuration = configuration;
        }

        #region AUTHENTICATION HELPER

        /// <summary>
        /// Validate API Key từ header
        /// </summary>
        private bool ValidateApiKey()
        {
            if (!Request.Headers.TryGetValue("X-Api-Key", out var apiKey))
            {
                _logger.LogWarning("❌ Missing X-Api-Key header");
                return false;
            }

            var expectedApiKey = _configuration["InternalApiSettings:ApiKey"];
            
            if (apiKey != expectedApiKey)
            {
                _logger.LogWarning("❌ Invalid X-Api-Key: {ApiKey}", apiKey.ToString());
                return false;
            }

            return true;
        }

        #endregion

        #region API #17: VALIDATE BOOKING

        /// <summary>
        /// API #17: Validate booking cho services khác
        /// </summary>
        /// <remarks>
        /// Use case:
        /// - PaymentService verify booking trước khi process payment
        /// - ShowtimeService check booking trước khi confirm/release seats
        /// - NotificationService verify booking trước khi gửi email
        /// 
        /// Authentication: X-Api-Key header
        /// 
        /// Sample request:
        /// GET /api/internal/bookings/1/validate
        /// Headers: X-Api-Key: YOUR_API_KEY
        /// </remarks>
        [HttpGet("{id}/validate")]
        [ProducesResponseType(typeof(BookingValidationDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BookingValidationDto>> ValidateBooking(int id)
        {
            // Step 1: Validate API Key
            if (!ValidateApiKey())
            {
                return Unauthorized(new { message = "Invalid or missing API Key" });
            }

            _logger.LogInformation(
                "🔍 [INTERNAL API #17] Validate Booking request for BookingId: {BookingId}",
                id);

            try
            {
                // Step 2: Call service
                var result = await _bookingService.ValidateBookingAsync(id);

                // Step 3: Return result (always 200 OK, check IsValid field)
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error in validate booking API");
                
                return Ok(new BookingValidationDto
                {
                    IsValid = false,
                    ErrorMessage = "Internal server error",
                    BookingId = id
                });
            }
        }

        #endregion

        #region API #19: EXPIRE PENDING BOOKINGS

        /// <summary>
        /// API #19: Expire pending bookings (Background job trigger)
        /// </summary>
        /// <remarks>
        /// Use case:
        /// - Cron job/Scheduler chạy mỗi 1-5 phút
        /// - Auto expire bookings đã hết hạn
        /// - Release reserved seats
        /// 
        /// Authentication: X-Api-Key header
        /// 
        /// Sample request:
        /// POST /api/internal/bookings/expire-pending
        /// Headers: X-Api-Key: YOUR_API_KEY
        /// 
        /// Sample response:
        /// {
        ///   "totalExpired": 5,
        ///   "successCount": 4,
        ///   "failureCount": 1,
        ///   "executedAt": "2025-01-15T10:30:00Z",
        ///   "executionTimeSeconds": 2.5
        /// }
        /// </remarks>
        [HttpPost("expire-pending")]
        [ProducesResponseType(typeof(ExpireBookingsResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ExpireBookingsResultDto>> ExpirePendingBookings()
        {
            // Step 1: Validate API Key
            if (!ValidateApiKey())
            {
                return Unauthorized(new { message = "Invalid or missing API Key" });
            }

            _logger.LogInformation("⏰ [INTERNAL API #19] Expire pending bookings job triggered");

            try
            {
                // Step 2: Execute job
                var result = await _bookingService.ExpirePendingBookingsAsync();

                // Step 3: Return result
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error in expire bookings job");
                
                return StatusCode(500, new
                {
                    message = "Failed to expire bookings",
                    error = ex.Message
                });
            }
        }

        #endregion

        #region HEALTH CHECK

        /// <summary>
        /// Health check endpoint (không cần API Key)
        /// </summary>
        [HttpGet("health")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult HealthCheck()
        {
            return Ok(new
            {
                status = "Healthy",
                service = "BookingService Internal API",
                timestamp = DateTime.UtcNow
            });
        }

        #endregion
    }
}