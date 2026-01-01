using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using BookingService.Models;
using BookingService.DTOs.Response;
using BookingService.DTOs.Internal;
using BookingService.Repositories.Interface;
using BookingService.Services.Interface;

namespace BookingService.Services
{
    /// <summary>
    /// Service quản lý vé điện tử
    /// </summary>
    public class TicketService : ITicketService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IQRCodeService _qrCodeService;
        private readonly ILogger<TicketService> _logger;

        public TicketService(
            IUnitOfWork unitOfWork,
            IQRCodeService qrCodeService,
            ILogger<TicketService> logger)
        {
            _unitOfWork = unitOfWork;
            _qrCodeService = qrCodeService;
            _logger = logger;
        }

        #region TICKET GENERATION

        /// <summary>
        /// API #4 Support: Tạo tickets sau khi confirm payment
        /// </summary>
        public async Task<List<Ticket>> GenerateTicketsAsync(Booking booking)
        {
            try
            {
                if (booking == null)
                    throw new ArgumentNullException(nameof(booking));

                if (booking.BookingDetails == null || !booking.BookingDetails.Any())
                    throw new InvalidOperationException("Booking không có BookingDetails");

                _logger.LogInformation(
                    "Bắt đầu tạo {Count} tickets cho Booking {BookingId}",
                    booking.BookingDetails.Count, booking.BookingId);

                var tickets = new List<Ticket>();

                foreach (var detail in booking.BookingDetails)
                {
                    var ticketCode = GenerateTicketCode(booking.BookingDate);

                    // Tạo QR code với đầy đủ thông tin
                    var qrCodeData = new QRCodeGenerationDto
                    {
                        TicketCode = ticketCode,
                        TicketId = 0, // Sẽ được set sau khi save
                        BookingId = booking.BookingId,
                        ShowtimeId = booking.ShowtimeId,
                        SeatLabel = detail.SeatLabel,
                        UserFullName = booking.UserFullName
                    };

                    var qrCode = await _qrCodeService.GenerateQRCodeAsync(qrCodeData);

                    var ticket = new Ticket
                    {
                        BookingId = booking.BookingId,
                        TicketCode = ticketCode,
                        QRCode = qrCode,

                        // Showtime info (snapshot)
                        ShowtimeId = booking.ShowtimeId,
                        MovieTitle = booking.MovieTitle,
                        MoviePosterUrl = null, // TODO: Get from ShowtimeService if needed
                        CinemaName = booking.CinemaName,
                        CinemaAddress = null, // TODO: Get from ShowtimeService if needed
                        RoomName = booking.RoomName,
                        ShowDate = booking.ShowDate,
                        ShowTime = booking.ShowDate, // ShowDate chứa cả time

                        // Seat info
                        SeatLabel = detail.SeatLabel,
                        SeatType = detail.SeatType,
                        Price = detail.FinalPrice,

                        // User info
                        UserFullName = booking.UserFullName,
                        UserEmail = booking.UserEmail,

                        // Status
                        Status = "Active",
                        IssuedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    tickets.Add(ticket);
                }

                // Bulk create
                await _unitOfWork.Tickets.BulkCreateAsync(tickets);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Đã tạo {Count} tickets cho Booking {BookingId}",
                    tickets.Count, booking.BookingId);

                return tickets;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo tickets cho Booking {BookingId}", booking.BookingId);
                throw;
            }
        }

        /// <summary>
        /// Generate unique ticket code
        /// Format: TK-YYYYMMDD-XXXXX (random 5 digits)
        /// </summary>
        public string GenerateTicketCode(DateTime bookingDate)
        {
            var dateStr = bookingDate.ToString("yyyyMMdd");
            var random = new Random();
            var randomNumber = random.Next(10000, 99999); // 5 digits

            return $"TK-{dateStr}-{randomNumber}";
        }

        #endregion

        #region TICKET QUERIES

        /// <summary>
        /// API #6: Lấy tickets theo booking ID
        /// </summary>
        public async Task<List<TicketDto>> GetTicketsByBookingIdAsync(int bookingId, string userId)
        {
            try
            {
                // Verify booking belongs to user
                var booking = await _unitOfWork.Bookings.GetByIdAsync(bookingId);
                if (booking == null)
                    throw new KeyNotFoundException($"Booking {bookingId} không tồn tại");

                if (booking.UserId != userId)
                    throw new UnauthorizedAccessException("Bạn không có quyền xem tickets này");

                if (booking.Status != "Confirmed")
                    throw new InvalidOperationException("Chỉ có thể xem tickets của booking đã Confirmed");

                var tickets = await _unitOfWork.Tickets.GetByBookingIdAsync(bookingId);

                return tickets.Select(MapToDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tickets cho Booking {BookingId}", bookingId);
                throw;
            }
        }

        /// <summary>
        /// API #7: Validate ticket (QR scan)
        /// </summary>
        public async Task<TicketValidationDto> ValidateTicketAsync(string ticketCode)
        {
            try
            {
                var ticket = await _unitOfWork.Tickets.GetByTicketCodeAsync(ticketCode);

                if (ticket == null)
                {
                    return new TicketValidationDto
                    {
                        IsValid = false,
                        Message = "Vé không tồn tại",
                        ErrorCode = "TICKET_NOT_FOUND"
                    };
                }

                // Check ticket status
                if (ticket.Status != "Active")
                {
                    return new TicketValidationDto
                    {
                        IsValid = false,
                        Message = $"Vé đã {ticket.Status}",
                        ErrorCode = ticket.Status == "Used" ? "ALREADY_USED" : "TICKET_CANCELLED",
                        TicketId = ticket.TicketId,
                        TicketCode = ticket.TicketCode,
                        Status = ticket.Status,
                        UsedAt = ticket.UsedAt
                    };
                }

                // Check if already used
                if (ticket.UsedAt.HasValue)
                {
                    return new TicketValidationDto
                    {
                        IsValid = false,
                        Message = $"Vé đã được sử dụng lúc {ticket.UsedAt:dd/MM/yyyy HH:mm}",
                        ErrorCode = "ALREADY_USED",
                        TicketId = ticket.TicketId,
                        TicketCode = ticket.TicketCode,
                        UsedAt = ticket.UsedAt
                    };
                }

                // Check booking status
                var booking = await _unitOfWork.Bookings.GetByIdAsync(ticket.BookingId);
                if (booking == null || booking.Status != "Confirmed")
                {
                    return new TicketValidationDto
                    {
                        IsValid = false,
                        Message = "Booking chưa được xác nhận thanh toán",
                        ErrorCode = "BOOKING_NOT_CONFIRMED"
                    };
                }

                // Check show date (phải là hôm nay)
                var today = DateTime.UtcNow.Date;
                var showDate = ticket.ShowDate.Date;

                if (showDate != today)
                {
                    return new TicketValidationDto
                    {
                        IsValid = false,
                        Message = $"Vé chỉ có hiệu lực vào ngày {showDate:dd/MM/yyyy}",
                        ErrorCode = "WRONG_DATE",
                        ShowDate = ticket.ShowDate
                    };
                }

                // Check if show time has passed (quá 30 phút sau giờ chiếu thì không cho vào)
                var showTime = ticket.ShowTime;
                var now = DateTime.UtcNow;
                var minutesAfterShow = (now - showTime).TotalMinutes;

                if (minutesAfterShow > 30)
                {
                    return new TicketValidationDto
                    {
                        IsValid = false,
                        Message = "Suất chiếu đã kết thúc quá 30 phút",
                        ErrorCode = "SHOW_ENDED"
                    };
                }

                // ✅ Valid ticket
                return new TicketValidationDto
                {
                    IsValid = true,
                    Message = "Vé hợp lệ",
                    TicketId = ticket.TicketId,
                    TicketCode = ticket.TicketCode,
                    MovieTitle = ticket.MovieTitle,
                    CinemaName = ticket.CinemaName,
                    RoomName = ticket.RoomName,
                    ShowDate = ticket.ShowDate,
                    ShowTime = ticket.ShowTime,
                    SeatLabel = ticket.SeatLabel,
                    UserFullName = ticket.UserFullName,
                    Status = ticket.Status
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi validate ticket {TicketCode}", ticketCode);
                throw;
            }
        }

        #endregion

        #region TICKET MANAGEMENT

        /// <summary>
        /// API #10: Check-in ticket (scan QR)
        /// </summary>
        public async Task<bool> CheckInTicketAsync(string ticketCode)
        {
            try
            {
                var ticket = await _unitOfWork.Tickets.GetByTicketCodeAsync(ticketCode);

                if (ticket == null)
                    throw new KeyNotFoundException($"Ticket {ticketCode} không tồn tại");

                if (ticket.Status != "Active")
                    throw new InvalidOperationException($"Ticket đã {ticket.Status}");

                if (ticket.UsedAt.HasValue)
                    throw new InvalidOperationException($"Ticket đã được sử dụng lúc {ticket.UsedAt:dd/MM/yyyy HH:mm}");

                // Update ticket
                ticket.Status = "Used";
                ticket.UsedAt = DateTime.UtcNow;
                ticket.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Tickets.UpdateAsync(ticket);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Check-in thành công Ticket {TicketCode}, Seat {Seat}",
                    ticketCode, ticket.SeatLabel);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi check-in ticket {TicketCode}", ticketCode);
                throw;
            }
        }

        /// <summary>
        /// Invalidate tickets khi cancel booking
        /// </summary>
        public async Task<bool> InvalidateTicketsAsync(int bookingId)
        {
            try
            {
                var tickets = await _unitOfWork.Tickets.GetByBookingIdAsync(bookingId);

                if (!tickets.Any())
                {
                    _logger.LogWarning("Không tìm thấy tickets cho Booking {BookingId}", bookingId);
                    return true; // Không có tickets thì coi như success
                }

                var now = DateTime.UtcNow;
                foreach (var ticket in tickets)
                {
                    ticket.Status = "Cancelled";
                    ticket.CancelledAt = now;
                    ticket.UpdatedAt = now;
                }

                await _unitOfWork.Tickets.BulkUpdateAsync(tickets);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Đã invalidate {Count} tickets cho Booking {BookingId}",
                    tickets.Count, bookingId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi invalidate tickets cho Booking {BookingId}", bookingId);
                throw;
            }
        }

        /// <summary>
        /// Lấy tickets theo user
        /// </summary>
        public async Task<List<TicketDto>> GetTicketsByUserAsync(string userId)
        {
            try
            {
                var tickets = await _unitOfWork.Tickets.GetByUserIdAsync(userId);
                return tickets.Select(MapToDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tickets cho User {UserId}", userId);
                throw;
            }
        }

        /// <summary>
        /// Lấy tickets theo showtime
        /// </summary>
        public async Task<List<TicketDto>> GetTicketsByShowtimeAsync(int showtimeId)
        {
            try
            {
                var tickets = await _unitOfWork.Tickets.GetByShowtimeIdAsync(showtimeId);
                return tickets.Select(MapToDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy tickets cho Showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        #endregion

        #region MAPPING

        private TicketDto MapToDto(Ticket ticket)
        {
            return new TicketDto
            {
                TicketId = ticket.TicketId,
                BookingId = ticket.BookingId,
                TicketCode = ticket.TicketCode,
                QRCode = ticket.QRCode,

                ShowtimeId = ticket.ShowtimeId,
                MovieTitle = ticket.MovieTitle,
                MoviePosterUrl = ticket.MoviePosterUrl,
                CinemaName = ticket.CinemaName,
                CinemaAddress = ticket.CinemaAddress,
                RoomName = ticket.RoomName,
                ShowDate = ticket.ShowDate,
                ShowTime = ticket.ShowTime,

                SeatLabel = ticket.SeatLabel,
                SeatType = ticket.SeatType,
                Price = ticket.Price,

                UserFullName = ticket.UserFullName,
                UserEmail = ticket.UserEmail,

                Status = ticket.Status,
                IssuedAt = ticket.IssuedAt,
                UsedAt = ticket.UsedAt
            };
        }

        #endregion
    }
}