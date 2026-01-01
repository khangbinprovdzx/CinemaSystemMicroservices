using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingService.Models
{
    /// <summary>
    /// PaymentHistory - Lịch sử thanh toán (track mọi thay đổi)
    /// </summary>
    public class PaymentHistory
    {
        [Key]
        public int PaymentHistoryId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [ForeignKey(nameof(BookingId))]
        public Booking Booking { get; set; } = null!;

        // ===== PAYMENT INFO =====
        [Required]
        [MaxLength(30)]
        public string PaymentStatus { get; set; } = string.Empty; 
        // Pending, Processing, Paid, Failed, Refunded

        [Required]
        public decimal Amount { get; set; }

        [Required]
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = string.Empty; 
        // Cash, Card, VNPay, Momo...

        [MaxLength(100)]
        public string? TransactionId { get; set; } // Từ Payment Gateway

        [MaxLength(500)]
        public string? PaymentResponse { get; set; } // JSON response từ gateway

        [MaxLength(500)]
        public string? Notes { get; set; }

        // ===== TIMESTAMPS =====
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}