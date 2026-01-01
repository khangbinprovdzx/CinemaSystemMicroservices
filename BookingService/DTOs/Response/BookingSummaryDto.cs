using System;

namespace BookingService.DTOs.Response
{
    /// <summary>
    /// DTO tóm tắt booking (cho danh sách lịch sử)
    /// </summary>
    public class BookingSummaryDto
    {
        public int BookingId { get; set; }

        // Movie Info
        public string MovieTitle { get; set; } = string.Empty;
        public string? MoviePosterUrl { get; set; }

        // Cinema Info
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;

        // Showtime
        public DateTime ShowDate { get; set; }

        // Booking Info
        public int TotalSeats { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;

        public DateTime BookingDate { get; set; }
        public DateTime? ConfirmedAt { get; set; }

        // Quick actions
        public bool CanCancel { get; set; } // Có thể hủy không?
        public bool CanViewTickets { get; set; } // Có thể xem vé không?
    }
}