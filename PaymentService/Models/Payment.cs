using System;
using System.ComponentModel.DataAnnotations;

namespace PaymentService.Models
{
    /// <summary>
    /// Payment - Thông tin thanh toán
    /// ✅ Đã bao gồm đầy đủ các field từ PaymentRequestedEvent
    /// </summary>
    public class Payment
    {
        [Key]
        public int PaymentId { get; set; }

        // ===== BOOKING INFO =====
        [Required]
        public int BookingId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string UserEmail { get; set; } = string.Empty;

        [MaxLength(100)]
        public string UserFullName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? UserPhoneNumber { get; set; }

        // ===== SHOWTIME INFO (snapshot từ PaymentRequestedEvent) =====
        public int ShowtimeId { get; set; }

        [MaxLength(200)]
        public string? MovieTitle { get; set; }

        [MaxLength(100)]
        public string? CinemaName { get; set; }

        [MaxLength(50)]
        public string? RoomName { get; set; }

        public DateTime ShowDate { get; set; }

        public int TotalSeats { get; set; }

        [MaxLength(500)]
        public string? SeatLabels { get; set; } // Ví dụ: "A1, A2, A3"

        // ===== PAYMENT INFO =====
        [Required]
        public decimal Amount { get; set; }

        [Required, MaxLength(50)]
        public string PaymentMethod { get; set; } = string.Empty; // Cash, VNPay, Momo, ZaloPay

        [Required, MaxLength(30)]
        public string PaymentStatus { get; set; } = "Pending"; // Pending, Processing, Success, Failed

        [MaxLength(100)]
        public string? TransactionCode { get; set; }

        [MaxLength(200)]
        public string? PaymentUrl { get; set; }

        // ===== GATEWAY RESPONSE =====
        public string? GatewayResponse { get; set; }

        [MaxLength(500)]
        public string? ErrorMessage { get; set; }

        [MaxLength(50)]
        public string? ErrorCode { get; set; }

        // ===== RABBITMQ CORRELATION =====
        [MaxLength(100)]
        public string? CorrelationId { get; set; }

        // ===== TIMESTAMPS =====
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ProcessedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // ===== METADATA =====
        [MaxLength(500)]
        public string? Notes { get; set; }

        // ===== RELATIONSHIPS =====
        public Invoice? Invoice { get; set; }
    }
}
