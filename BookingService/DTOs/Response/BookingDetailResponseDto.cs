using System;
using System.Collections.Generic;

namespace BookingService.DTOs.Response
{
    /// <summary>
    /// DTO chi tiết đầy đủ cho Booking (bao gồm seats & tickets)
    /// </summary>
    public class BookingDetailResponseDto
    {
        public int BookingId { get; set; }

        // User Info
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserPhoneNumber { get; set; } = string.Empty;

        // Showtime Info
        public int ShowtimeId { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string? MoviePosterUrl { get; set; }
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? CinemaAddress { get; set; }
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }

        // Booking Info
        public decimal TotalPrice { get; set; }
        public int TotalSeats { get; set; }
        public string Status { get; set; } = string.Empty;

        // Payment Info
        public string PaymentStatus { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string? PaymentTransactionId { get; set; }

        // Timestamps
        public DateTime BookingDate { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int RemainingSeconds { get; set; } // Countdown timer
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancelReason { get; set; }

        // Seats Detail
        public List<BookingSeatDto> Seats { get; set; } = new();

        // Tickets (nếu đã confirmed)
        public List<TicketDto> Tickets { get; set; } = new();

        public string? Notes { get; set; }
    }
}