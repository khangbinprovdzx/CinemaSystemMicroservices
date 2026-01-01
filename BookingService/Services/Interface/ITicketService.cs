using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.DTOs.Response;
using BookingService.Models;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// Ticket service - Quản lý vé điện tử
    /// </summary>
    public interface ITicketService
    {
        // ===== TICKET GENERATION =====

        /// <summary>
        /// Tạo tickets sau khi confirm payment
        /// </summary>
        Task<List<Ticket>> GenerateTicketsAsync(Booking booking);

        /// <summary>
        /// Tạo ticket code unique
        /// Format: TK-YYYYMMDD-XXXXX
        /// </summary>
        string GenerateTicketCode(DateTime bookingDate);

        // ===== TICKET QUERIES =====

        /// <summary>
        /// API #6: Lấy tickets theo booking ID
        /// </summary>
        Task<List<TicketDto>> GetTicketsByBookingIdAsync(int bookingId, string userId);

        /// <summary>
        /// API #7: Validate ticket (QR scan)
        /// </summary>
        Task<TicketValidationDto> ValidateTicketAsync(string ticketCode);

        /// <summary>
        /// API #10: Check-in ticket (scan QR)
        /// </summary>
        Task<bool> CheckInTicketAsync(string ticketCode);

        // ===== TICKET MANAGEMENT =====

        /// <summary>
        /// Invalidate tickets khi cancel booking
        /// </summary>
        Task<bool> InvalidateTicketsAsync(int bookingId);

        /// <summary>
        /// Lấy tickets theo user
        /// </summary>
        Task<List<TicketDto>> GetTicketsByUserAsync(string userId);

        /// <summary>
        /// Lấy tickets theo showtime
        /// </summary>
        Task<List<TicketDto>> GetTicketsByShowtimeAsync(int showtimeId);
    }
}