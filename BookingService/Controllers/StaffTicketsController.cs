using Microsoft.AspNetCore.Mvc;
using BookingService.Services.Interface;
using BookingService.DTOs.Common;

namespace BookingService.Controllers
{
    /// <summary>
    /// Staff Ticket APIs
    /// </summary>
    [Route("api/staff")]
    [ApiController]
    public class StaffTicketsController : BaseController
    {
        private readonly ITicketService _ticketService;
        private readonly ILogger<StaffTicketsController> _logger;

        public StaffTicketsController(
            ITicketService ticketService,
            ILogger<StaffTicketsController> logger)
        {
            _ticketService = ticketService;
            _logger = logger;
        }

        /// <summary>
        /// API #10: Check-in ticket (scan QR)
        /// POST /api/staff/tickets/{ticketCode}/check-in
        /// Auth: Staff/Admin
        /// </summary>
        [HttpPost("tickets/{ticketCode}/check-in")]
        public async Task<IActionResult> CheckInTicket(string ticketCode)
        {
            try
            {
                // Check Staff/Admin role
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                var userId = GetUserId();
                var userRole = GetUserRole();

                _logger.LogInformation(
                    "API #10: Staff {UserId} ({Role}) check-in ticket {TicketCode}",
                    userId, userRole, ticketCode);

                if (string.IsNullOrWhiteSpace(ticketCode))
                {
                    return ErrorResponse("Ticket code không được rỗng", 400);
                }

                // Validate ticket trước khi check-in
                var validationResult = await _ticketService.ValidateTicketAsync(ticketCode);

                if (!validationResult.IsValid)
                {
                    _logger.LogWarning(
                        "❌ Ticket {TicketCode} không hợp lệ: {Reason}",
                        ticketCode, validationResult.ErrorCode);

                    return ErrorResponse(validationResult.Message, 400);
                }

                // Check-in ticket
                var success = await _ticketService.CheckInTicketAsync(ticketCode);

                if (success)
                {
                    _logger.LogInformation(
                        "✅ Check-in thành công ticket {TicketCode} by Staff {UserId}",
                        ticketCode, userId);

                    return SuccessResponse(new
                    {
                        ticketCode = ticketCode,
                        checkedInAt = DateTime.UtcNow,
                        checkedInBy = userId,
                        movieTitle = validationResult.MovieTitle,
                        seatLabel = validationResult.SeatLabel,
                        userName = validationResult.UserFullName
                    }, "Check-in thành công");
                }

                return ErrorResponse("Check-in thất bại", 500);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Ticket {TicketCode} không tồn tại", ticketCode);
                return ErrorResponse(ex.Message, 404);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Lỗi validate ticket {TicketCode}", ticketCode);
                return ErrorResponse(ex.Message, 400);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi check-in ticket {TicketCode}", ticketCode);
                return ErrorResponse("Lỗi hệ thống khi check-in ticket", 500);
            }
        }

        /// <summary>
        /// BONUS: Lấy danh sách tickets theo showtime (cho Staff)
        /// GET /api/staff/tickets/showtime/{showtimeId}
        /// Auth: Staff/Admin
        /// </summary>
        [HttpGet("tickets/showtime/{showtimeId}")]
        public async Task<IActionResult> GetTicketsByShowtime(int showtimeId)
        {
            try
            {
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                _logger.LogInformation(
                    "Staff {UserId} lấy tickets cho Showtime {ShowtimeId}",
                    GetUserId(), showtimeId);

                var tickets = await _ticketService.GetTicketsByShowtimeAsync(showtimeId);

                return SuccessResponse(new
                {
                    showtimeId = showtimeId,
                    totalTickets = tickets.Count,
                    activeTickets = tickets.Count(t => t.Status == "Active"),
                    usedTickets = tickets.Count(t => t.Status == "Used"),
                    tickets = tickets
                }, $"Lấy {tickets.Count} tickets thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tickets cho Showtime {ShowtimeId}", showtimeId);
                return ErrorResponse("Lỗi hệ thống khi lấy tickets", 500);
            }
        }

        /// <summary>
        /// BONUS: Thống kê tickets theo showtime
        /// GET /api/staff/tickets/showtime/{showtimeId}/statistics
        /// Auth: Staff/Admin
        /// </summary>
        [HttpGet("tickets/showtime/{showtimeId}/statistics")]
        public async Task<IActionResult> GetTicketStatistics(int showtimeId)
        {
            try
            {
                var roleCheck = RequireStaffRole();
                if (roleCheck != null) return roleCheck;

                _logger.LogInformation(
                    "Staff {UserId} lấy thống kê tickets cho Showtime {ShowtimeId}",
                    GetUserId(), showtimeId);

                var tickets = await _ticketService.GetTicketsByShowtimeAsync(showtimeId);

                var statistics = new
                {
                    showtimeId = showtimeId,
                    totalTickets = tickets.Count,
                    activeTickets = tickets.Count(t => t.Status == "Active"),
                    usedTickets = tickets.Count(t => t.Status == "Used"),
                    cancelledTickets = tickets.Count(t => t.Status == "Cancelled"),
                    totalRevenue = tickets.Where(t => t.Status != "Cancelled").Sum(t => t.Price),
                    checkInRate = tickets.Count > 0
                        ? Math.Round((double)tickets.Count(t => t.Status == "Used") / tickets.Count * 100, 2)
                        : 0,
                    seatTypeBreakdown = tickets
                        .Where(t => t.Status != "Cancelled")
                        .GroupBy(t => t.SeatType)
                        .Select(g => new
                        {
                            seatType = g.Key,
                            count = g.Count(),
                            revenue = g.Sum(t => t.Price)
                        })
                        .ToList()
                };

                return SuccessResponse(statistics, "Lấy thống kê thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê tickets cho Showtime {ShowtimeId}", showtimeId);
                return ErrorResponse("Lỗi hệ thống khi lấy thống kê", 500);
            }
        }
    }
}