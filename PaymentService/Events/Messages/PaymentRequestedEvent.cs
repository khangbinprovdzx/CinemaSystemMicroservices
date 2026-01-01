using System;
using System.Collections.Generic;

namespace PaymentService.Events.Messages
{
    /// <summary>
    /// Event nhận từ BookingService → PaymentService
    /// </summary>
    public class PaymentRequestedEvent
    {
        // ===== BOOKING INFO =====
        public int BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserPhoneNumber { get; set; } = string.Empty;

        // ===== PAYMENT INFO =====
        public decimal TotalAmount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? PaymentTransactionId { get; set; }

        // ===== SHOWTIME INFO (for invoice) =====
        public int ShowtimeId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }
        public int TotalSeats { get; set; }
        public List<string> SeatLabels { get; set; } = new();

        // ===== METADATA =====
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
        public string? Notes { get; set; }
    }
}
