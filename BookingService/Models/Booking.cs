using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BookingService.Models
{
    /// <summary>
    /// Booking - Đơn đặt vé (1 user đặt nhiều ghế cho 1 showtime)
    /// </summary>
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        // ===== USER INFO (từ JWT/UserService) =====
        [Required]
        [MaxLength(50)]
        public string UserId { get; set; } = string.Empty; // Từ JWT Claims

        [Required]
        [MaxLength(100)]
        public string UserEmail { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserFullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string UserPhoneNumber { get; set; } = string.Empty;

        // ===== SHOWTIME INFO (từ ShowtimeService) =====
        [Required]
        public int ShowtimeId { get; set; }

        // Snapshot data (backup nếu ShowtimeService thay đổi)
        [Required]
        public int MovieId { get; set; }

        [MaxLength(200)]
        public string MovieTitle { get; set; } = string.Empty;

        [Required]
        public int CinemaId { get; set; }

        [MaxLength(100)]
        public string CinemaName { get; set; } = string.Empty;

        [Required]
        public int RoomId { get; set; }

        [MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        public DateTime ShowDate { get; set; } // StartTime của Showtime

        // ===== BOOKING INFO =====
        [Required]
        public decimal TotalPrice { get; set; }

        [Required]
        public int TotalSeats { get; set; } // Số ghế đã đặt

        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "Pending"; 
        // Pending → Confirmed → Cancelled
        // Expired (nếu không thanh toán trong 10 phút)

        // ===== PAYMENT INFO =====
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = "Cash"; 
        // Cash, Card, VNPay, Momo, ZaloPay

        [MaxLength(30)]
        public string PaymentStatus { get; set; } = "Pending"; 
        // Pending → Paid → Refunded

        [MaxLength(100)]
        public string? PaymentTransactionId { get; set; } // Từ Payment Gateway

        // ===== TIMESTAMPS =====
        [Required]
        public DateTime BookingDate { get; set; } = DateTime.UtcNow; // Thời gian đặt

        [Required]
        public DateTime ExpiresAt { get; set; } // Hết hạn sau 10 phút nếu chưa thanh toán

        public DateTime? ConfirmedAt { get; set; } // Thời gian xác nhận thanh toán

        public DateTime? CancelledAt { get; set; } // Thời gian hủy

        [MaxLength(500)]
        public string? CancelReason { get; set; } // Lý do hủy

        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // ===== RELATIONSHIPS =====
        public ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public ICollection<PaymentHistory> PaymentHistories { get; set; } = new List<PaymentHistory>();
    }
}