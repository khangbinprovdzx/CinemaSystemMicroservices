using System;

namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO validate booking cho services khác
    /// </summary>
    public class BookingValidationDto
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }

        // Booking Info
        public int BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int ShowtimeId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public decimal TotalPrice { get; set; }
        public int TotalSeats { get; set; }

        public DateTime BookingDate { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }
}