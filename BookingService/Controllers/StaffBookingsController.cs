using Microsoft.AspNetCore.Mvc;
using BookingService.Services.Interface;
using BookingService.DTOs.Request;
using BookingService.DTOs.Common;

namespace BookingService.Controllers
{
    /// <summary>
    /// Staff Booking APIs - Quản lý bookings cho Staff/Admin
    /// </summary>
    [Route("api/staff")]
    [ApiController]
    public class StaffBookingsController : BaseController
    {
        private readonly IBookingService _bookingService;
        private readonly ILogger<StaffBookingsController> _logger;

        public StaffBookingsController(
            IBookingService bookingService,
            ILogger<StaffBookingsController> logger)
        {
            _bookingService = bookingService;
            _logger = logger;
        }

        #region API #8: GET ALL BOOKINGS

        /// <summary>
        /// API #8: Lấy tất cả bookings với filters (Admin/Staff view)
        /// GET /api/staff/bookings
        /// Auth: Staff/Admin
        /// Filters: userId, showtimeId, cinemaId, status, paymentStatus, date range
        /// </summary>
        [HttpGet("bookings")]
        public async Task<IActionResult> GetAllBookings([FromQuery] BookingFilterDto filter)
        {
            try
            {
                // ✅ Check Staff/Admin role
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                var staffUserId = GetUserId();
                var staffRole = GetUserRole();

                _logger.LogInformation(
                    "📊 API #8: GetAllBookings - Staff {UserId} ({Role}), Page {Page}, Filters: Status={Status}, Cinema={CinemaId}, Showtime={ShowtimeId}",
                    staffUserId, staffRole, filter.PageNumber, filter.Status, filter.CinemaId, filter.ShowtimeId);

                // Validate pagination
                if (filter.PageNumber < 1)
                    filter.PageNumber = 1;

                if (filter.PageSize < 1 || filter.PageSize > 100)
                    filter.PageSize = 20;

                // ✅ Call service
                var result = await _bookingService.GetAllBookingsAsync(filter);

                _logger.LogInformation(
                    "✅ Lấy {Count} bookings (Total: {Total}), Page {Page}/{TotalPages}",
                    result.Items.Count, result.TotalCount, result.Page, result.TotalPages);

                return SuccessResponse(result, $"Lấy {result.TotalCount} bookings thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #8: GetAllBookings");
                return ErrorResponse("Lỗi hệ thống khi lấy danh sách bookings", 500);
            }
        }

        #endregion

        #region API #11: STAFF CANCEL BOOKING

        /// <summary>
        /// API #11: Hủy booking (Staff/Admin - không giới hạn thời gian)
        /// POST /api/staff/bookings/{id}/cancel
        /// Auth: Staff/Admin
        /// </summary>
        [HttpPost("bookings/{id}/cancel")]
        public async Task<IActionResult> StaffCancelBooking(
            int id,
            [FromBody] CancelBookingDto dto)
        {
            try
            {
                // Check Staff/Admin role
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Dữ liệu không hợp lệ",
                        ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()));
                }

                var staffUserId = GetUserId();
                var staffRole = GetUserRole();

                _logger.LogInformation(
                    "🚫 API #11: StaffCancelBooking - Staff {UserId} ({Role}) hủy Booking {BookingId}, Reason: {Reason}",
                    staffUserId, staffRole, id, dto.CancelReason);

                // Bổ sung thông tin staff vào reason
                dto.CancelReason = $"[Cancelled by {staffRole} {staffUserId}] {dto.CancelReason}";

                var success = await _bookingService.StaffCancelBookingAsync(id, dto);

                if (!success)
                {
                    return BadRequest(ApiResponseDto<object>.FailResponse(
                        "Không thể hủy booking. Vui lòng kiểm tra trạng thái booking."));
                }

                _logger.LogInformation(
                    "✅ Staff {UserId} đã hủy Booking {BookingId} thành công",
                    staffUserId, id);

                return SuccessResponse(
                    new { bookingId = id, cancelledBy = staffUserId },
                    "Hủy booking thành công");
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Booking {BookingId} không tồn tại", id);
                return ErrorResponse(ex.Message, 404);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi API #11: StaffCancelBooking");
                return ErrorResponse("Lỗi hệ thống khi hủy booking", 500);
            }
        }

        #endregion

        #region BONUS ENDPOINTS

        /// <summary>
        /// BONUS: Lấy booking detail cho Staff (không cần check ownership)
        /// GET /api/staff/bookings/{id}
        /// Auth: Staff/Admin
        /// </summary>
        [HttpGet("bookings/{id}")]
        public async Task<IActionResult> GetBookingDetail(int id)
        {
            try
            {
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                _logger.LogInformation(
                    "📋 Staff {UserId} lấy chi tiết Booking {BookingId}",
                    GetUserId(), id);

                // Staff có thể xem bất kỳ booking nào (không check userId)
                var booking = await _bookingService.GetBookingByIdAsync(id, "STAFF_OVERRIDE");

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<object>.FailResponse(
                        "Không tìm thấy booking"));
                }

                return SuccessResponse(booking, "Lấy thông tin booking thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi lấy booking detail");
                return ErrorResponse("Lỗi hệ thống khi lấy thông tin booking", 500);
            }
        }

        /// <summary>
        /// BONUS: Thống kê bookings
        /// GET /api/staff/bookings/statistics
        /// Auth: Staff/Admin
        /// </summary>
        [HttpGet("bookings/statistics")]
        public async Task<IActionResult> GetBookingStatistics([FromQuery] BookingFilterDto filter)
        {
            try
            {
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                _logger.LogInformation(
                    "📊 Staff {UserId} lấy thống kê bookings",
                    GetUserId());

                // Lấy tất cả bookings với filter (không phân trang)
                filter.PageSize = int.MaxValue;
                var allBookings = await _bookingService.GetAllBookingsAsync(filter);

                var statistics = new
                {
                    totalBookings = allBookings.TotalCount,
                    
                    // By Status
                    byStatus = allBookings.Items
                        .GroupBy(b => b.Status)
                        .Select(g => new
                        {
                            status = g.Key,
                            count = g.Count(),
                            totalRevenue = g.Sum(b => b.TotalPrice)
                        })
                        .ToList(),
                    
                    // By Payment Status
                    byPaymentStatus = allBookings.Items
                        .GroupBy(b => b.PaymentStatus)
                        .Select(g => new
                        {
                            paymentStatus = g.Key,
                            count = g.Count(),
                            totalAmount = g.Sum(b => b.TotalPrice)
                        })
                        .ToList(),
                    
                    // By Cinema
                    byCinema = allBookings.Items
                        .GroupBy(b => new { b.CinemaId, b.CinemaName })
                        .Select(g => new
                        {
                            cinemaId = g.Key.CinemaId,
                            cinemaName = g.Key.CinemaName,
                            count = g.Count(),
                            totalRevenue = g.Where(b => b.PaymentStatus == "Paid").Sum(b => b.TotalPrice)
                        })
                        .OrderByDescending(x => x.count)
                        .Take(10)
                        .ToList(),
                    
                    // Total Revenue
                    totalRevenue = allBookings.Items
                        .Where(b => b.PaymentStatus == "Paid")
                        .Sum(b => b.TotalPrice),
                    
                    totalSeats = allBookings.Items
                        .Where(b => b.Status == "Confirmed")
                        .Sum(b => b.TotalSeats),
                    
                    averageBookingValue = allBookings.Items.Any()
                        ? Math.Round(allBookings.Items.Average(b => b.TotalPrice), 2)
                        : 0
                };

                return SuccessResponse(statistics, "Lấy thống kê thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi lấy thống kê");
                return ErrorResponse("Lỗi hệ thống khi lấy thống kê", 500);
            }
        }

        #endregion
    }
}