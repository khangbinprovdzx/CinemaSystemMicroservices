using System;
using System.Collections.Generic;

namespace BookingService.DTOs.Response
{
    /// <summary>
    /// DTO cơ bản cho Booking (dùng trong list)
    /// </summary>
    public class BookingDto
    {
        public int BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserPhoneNumber { get; set; } = string.Empty;

        // Showtime Info
        public int ShowtimeId { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }

        // Booking Info
        public decimal TotalPrice { get; set; }
        public int TotalSeats { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;

        // Timestamps
        public DateTime BookingDate { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CancelledAt { get; set; }

        public string? Notes { get; set; }
    }
}