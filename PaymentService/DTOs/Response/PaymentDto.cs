using System;

namespace PaymentService.DTOs.Response
{
    /// <summary>
    /// DTO trả về thông tin thanh toán (Payment)
    /// </summary>
    public class PaymentDto
    {
        // ====== BASIC INFO ======
        public int PaymentId { get; set; }
        public int BookingId { get; set; }

        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;

        // ====== SHOWTIME INFO ======
        public int ShowtimeId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }
        public int TotalSeats { get; set; }
        public string SeatLabels { get; set; } = string.Empty;

        // ====== PAYMENT INFO ======
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty; // Cash, VNPay, Momo, ZaloPay
        public string PaymentStatus { get; set; } = string.Empty; // Pending, Success, Failed
        public string? TransactionCode { get; set; }
        public string? PaymentUrl { get; set; }
        public string? ErrorMessage { get; set; }
        public string? CorrelationId { get; set; }

        // ====== TIMESTAMPS ======
        public DateTime CreatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        // ====== INVOICE INFO ======
        public string? InvoiceNumber { get; set; }
    }
}
