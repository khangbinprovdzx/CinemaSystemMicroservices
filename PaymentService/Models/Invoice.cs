using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models
{
    /// <summary>
    /// Invoice - Hóa đơn thanh toán
    /// ✅ IMPROVED: Thêm thông tin chi tiết
    /// </summary>
    public class Invoice
    {
        [Key]
        public int InvoiceId { get; set; }

        [Required]
        public int PaymentId { get; set; }

        [ForeignKey(nameof(PaymentId))]
        public Payment Payment { get; set; } = null!;

        // ===== BOOKING INFO (Snapshot) =====
        [Required]
        public int BookingId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserEmail { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserFullName { get; set; } = string.Empty;

        [MaxLength(20)]
        public string UserPhoneNumber { get; set; } = string.Empty;

        // ===== MOVIE INFO (Snapshot) =====
        [Required]
        [MaxLength(200)]
        public string MovieTitle { get; set; } = string.Empty;

        [MaxLength(100)]
        public string CinemaName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        public DateTime ShowDate { get; set; }

        public int TotalSeats { get; set; }

        [MaxLength(500)]
        public string SeatLabels { get; set; } = string.Empty; // "A1, A2, A3"

        // ===== PAYMENT INFO =====
        [Required]
        public decimal TotalAmount { get; set; }

        [Required]
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? TransactionCode { get; set; }

        // ===== INVOICE INFO =====
        [Required]
        [MaxLength(50)]
        public string InvoiceNumber { get; set; } = string.Empty; // INV-20250115-001

        [Required]
        public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
