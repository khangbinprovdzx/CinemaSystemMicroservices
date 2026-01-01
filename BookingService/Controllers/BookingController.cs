using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BookingService.DTOs.Request;
using BookingService.DTOs.Common;
using BookingService.Services.Interface;
using BookingService.Helpers;

namespace BookingService.Controllers
{
    /// <summary>
    /// BookingController - PUBLIC APIs cho Customer
    /// ✅ FIXED: Không duplicate reserve seats
    /// </summary>
    [Route("api/bookings")]
    [ApiController]
    //[Authorize]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly ILogger<BookingsController> _logger;

        public BookingsController(
            IBookingService bookingService,
            ILogger<BookingsController> logger)
        {
            _bookingService = bookingService;
            _logger = logger;
        }

        #region API #1: CREATE BOOKING

        /// <summary>
        /// API #1: Tạo booking mới (Reserve seats)
        /// POST /api/bookings
        /// Auth: Required (Customer)
        /// ✅ FIXED: Chỉ reserve seats 1 lần trong service layer
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto dto)
        {
            try
            {
                // Validate model
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Dữ liệu không hợp lệ",
                        ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()));
                }

                // Get userId from JWT token
                var userId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Token không hợp lệ"));
                }

                // Get JWT token to forward to ShowtimeService
                var jwtToken = JwtHelper.GetJwtToken(HttpContext);
                if (string.IsNullOrEmpty(jwtToken))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Không tìm thấy token"));
                }

                _logger.LogInformation(
                    "🎫 API #1: CreateBooking - User {UserId}, Showtime {ShowtimeId}, {Count} seats",
                    userId, dto.ShowtimeId, dto.ShowtimeSeatIds.Count);

                // ✅ GỌI SERVICE - Service sẽ lo validate + reserve seats
                var booking = await _bookingService.CreateBookingAsync(dto, userId, jwtToken);

                if (booking == null)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Không thể tạo booking. Vui lòng kiểm tra lại ghế hoặc thử lại."));
                }

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    booking,
                    "Đặt vé thành công! Vui lòng thanh toán trong 10 phút."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #1: CreateBooking");
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        #endregion

        #region API #2: GET BOOKING BY ID

        /// <summary>
        /// API #2: Lấy chi tiết booking theo ID
        /// GET /api/bookings/{id}
        /// Auth: Required (Customer - chỉ xem booking của mình)
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetBookingById(int id)
        {
            try
            {
                var userId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Token không hợp lệ"));
                }

                _logger.LogInformation(
                    "📋 API #2: GetBookingById - User {UserId}, Booking {BookingId}",
                    userId, id);

                var booking = await _bookingService.GetBookingByIdAsync(id, userId);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<object>.FailResponse(
                        "Không tìm thấy booking hoặc bạn không có quyền xem"));
                }

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    booking,
                    "Lấy thông tin booking thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #2: GetBookingById");
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        #endregion

        #region API #3: GET MY BOOKINGS (History)

        /// <summary>
        /// API #3: Lấy danh sách bookings của user (history)
        /// GET /api/bookings/my-bookings
        /// Auth: Required (Customer)
        /// </summary>
        [HttpGet("my-bookings")]
        public async Task<IActionResult> GetMyBookings([FromQuery] BookingFilterDto filter)
        {
            try
            {
                var userId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Token không hợp lệ"));
                }

                _logger.LogInformation(
                    "📜 API #3: GetMyBookings - User {UserId}, Page {Page}",
                    userId, filter.PageNumber);

                var result = await _bookingService.GetMyBookingsAsync(userId, filter);

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    result,
                    "Lấy lịch sử booking thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #3: GetMyBookings");
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        #endregion

        #region API #4: INITIATE PAYMENT
        /// <summary>
        /// API #4: Khởi tạo thanh toán (gửi request tới PaymentService)
        /// POST /api/bookings/{id}/initiate-payment
        /// Auth: Required (Customer)
        /// ✅ UPDATED: Sử dụng RabbitMQ thay vì confirm trực tiếp
        /// </summary>
        [HttpPost("{id}/initiate-payment")]
        public async Task<IActionResult> InitiatePayment(
        int id,
        [FromBody] ConfirmPaymentDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                    "Dữ liệu không hợp lệ",
                    ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()));
                }
                var userId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Token không hợp lệ"));
                }

                _logger.LogInformation(
                    "💳 API #4: InitiatePayment - User {UserId}, Booking {BookingId}",
                    userId, id);

                var result = await _bookingService.InitiatePaymentAsync(id, dto, userId);

                if (result == null)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Không thể khởi tạo thanh toán. Booking có thể đã hết hạn hoặc đã được xử lý."));
                }

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    result,
                    "Yêu cầu thanh toán đã được gửi! Vui lòng đợi xác nhận."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #4: InitiatePayment");
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }
        
        /// <summary>
        /// [DEPRECATED] API #4: Xác nhận thanh toán (old endpoint)
        /// POST /api/bookings/{id}/confirm-payment
        /// ⚠️ Sử dụng /initiate-payment thay thế
        /// </summary>
        [HttpPost("{id}/confirm-payment")]
        [Obsolete("Use /initiate-payment instead")]
        public async Task<IActionResult> ConfirmPayment(
        int id,
        [FromBody] ConfirmPaymentDto dto)
        {
            // Redirect to new endpoint
            return await InitiatePayment(id, dto);
        }

        #endregion

        #region API #5: CANCEL BOOKING

        /// <summary>
        /// API #5: Hủy booking
        /// POST /api/bookings/{id}/cancel
        /// Auth: Required (Customer)
        /// Business Rules:
        /// - Chỉ cancel nếu >2 giờ trước showtime
        /// - Refund 100% nếu >24h, 50% nếu 2-24h
        /// </summary>
        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(
            int id,
            [FromBody] CancelBookingDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Dữ liệu không hợp lệ",
                        ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()));
                }

                var userId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Token không hợp lệ"));
                }

                var jwtToken = JwtHelper.GetJwtToken(HttpContext);
                if (string.IsNullOrEmpty(jwtToken))
                {
                    return Unauthorized(ApiResponseDto<object>.FailResponse("Không tìm thấy token"));
                }

                _logger.LogInformation(
                    "🚫 API #5: CancelBooking - User {UserId}, Booking {BookingId}",
                    userId, id);

                var success = await _bookingService.CancelBookingAsync(id, dto, userId, jwtToken);

                if (!success)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Không thể hủy booking. Vui lòng kiểm tra điều kiện hủy vé."));
                }

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    new { bookingId = id },
                    "Hủy booking thành công. Số tiền sẽ được hoàn lại theo chính sách."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #5: CancelBooking");
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        #endregion
    }
}