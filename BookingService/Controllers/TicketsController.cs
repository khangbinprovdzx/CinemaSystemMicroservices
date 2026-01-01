using Microsoft.AspNetCore.Mvc;
using BookingService.Services.Interface;
using BookingService.DTOs.Common;
using BookingService.DTOs.Response;

namespace BookingService.Controllers
{
    /// <summary>
    /// Customer Ticket APIs
    /// </summary>
    [Route("api")]
    [ApiController]
    public class TicketsController : BaseController
    {
        private readonly ITicketService _ticketService;
        private readonly ILogger<TicketsController> _logger;

        public TicketsController(
            ITicketService ticketService,
            ILogger<TicketsController> logger)
        {
            _ticketService = ticketService;
            _logger = logger;
        }

        /// <summary>
        /// API #6: Lấy tickets theo booking ID
        /// GET /api/bookings/{id}/tickets
        /// Auth: Customer (chỉ xem tickets của booking mình)
        /// </summary>
        [HttpGet("bookings/{bookingId}/tickets")]
        public async Task<IActionResult> GetTicketsByBookingId(int bookingId)
        {
            try
            {
                // Check authentication
                var authCheck = RequireAuthentication();
                if (authCheck != null) return authCheck;

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return ErrorResponse("Không tìm thấy userId trong token", 401);
                }

                _logger.LogInformation(
                    "API #6: User {UserId} lấy tickets cho Booking {BookingId}",
                    userId, bookingId);

                var tickets = await _ticketService.GetTicketsByBookingIdAsync(bookingId, userId);

                return SuccessResponse(tickets, $"Lấy {tickets.Count} tickets thành công");
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Booking {BookingId} không tồn tại", bookingId);
                return ErrorResponse(ex.Message, 404);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "User không có quyền xem Booking {BookingId}", bookingId);
                return ErrorResponse(ex.Message, 403);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Lỗi validate Booking {BookingId}", bookingId);
                return ErrorResponse(ex.Message, 400);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tickets cho Booking {BookingId}", bookingId);
                return ErrorResponse("Lỗi hệ thống khi lấy tickets", 500);
            }
        }

        /// <summary>
        /// API #7: Validate ticket (QR scan)
        /// GET /api/tickets/{ticketCode}/validate
        /// Auth: PUBLIC (Staff scan QR không cần JWT)
        /// </summary>
        [HttpGet("tickets/{ticketCode}/validate")]
        public async Task<IActionResult> ValidateTicket(string ticketCode)
        {
            try
            {
                _logger.LogInformation("API #7: Validate ticket {TicketCode}", ticketCode);

                if (string.IsNullOrWhiteSpace(ticketCode))
                {
                    return ErrorResponse("Ticket code không được rỗng", 400);
                }

                var validationResult = await _ticketService.ValidateTicketAsync(ticketCode);

                // Trả về kết quả validation (kể cả valid hay invalid)
                if (validationResult.IsValid)
                {
                    _logger.LogInformation("✅ Ticket {TicketCode} hợp lệ", ticketCode);
                    return SuccessResponse(validationResult, "Vé hợp lệ");
                }
                else
                {
                    _logger.LogWarning(
                        "❌ Ticket {TicketCode} không hợp lệ: {Reason}",
                        ticketCode, validationResult.ErrorCode);

                    // Vẫn trả về 200 OK nhưng IsValid = false
                    return SuccessResponse(validationResult, validationResult.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi validate ticket {TicketCode}", ticketCode);
                return ErrorResponse("Lỗi hệ thống khi validate ticket", 500);
            }
        }

        /// <summary>
        /// BONUS: Lấy tất cả tickets của user hiện tại
        /// GET /api/tickets/my-tickets
        /// Auth: Customer
        /// </summary>
        [HttpGet("tickets/my-tickets")]
        public async Task<IActionResult> GetMyTickets()
        {
            try
            {
                var authCheck = RequireAuthentication();
                if (authCheck != null) return authCheck;

                var userId = GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return ErrorResponse("Không tìm thấy userId trong token", 401);
                }

                _logger.LogInformation("User {UserId} lấy danh sách tickets", userId);

                var tickets = await _ticketService.GetTicketsByUserAsync(userId);

                return SuccessResponse(tickets, $"Lấy {tickets.Count} tickets thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tickets cho user");
                return ErrorResponse("Lỗi hệ thống khi lấy tickets", 500);
            }
        }
    }
}