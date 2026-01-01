using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingService.Models
{
    /// <summary>
    /// Ticket - Vé điện tử (1 vé/ghế)
    /// Được tạo sau khi thanh toán thành công
    /// </summary>
    public class Ticket
    {
        [Key]
        public int TicketId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [ForeignKey(nameof(BookingId))]
        public Booking Booking { get; set; } = null!;

        // ===== TICKET INFO =====
        [Required]
        [MaxLength(100)]
        public string TicketCode { get; set; } = string.Empty; // Unique: TK-20250115-001

        [Required]
        public string QRCode { get; set; } = string.Empty; // Base64 hoặc URL

        // ===== SNAPSHOT DATA (để in vé) =====
        [Required]
        public int ShowtimeId { get; set; }

        [Required]
        [MaxLength(200)]
        public string MovieTitle { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? MoviePosterUrl { get; set; }

        [Required]
        [MaxLength(100)]
        public string CinemaName { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? CinemaAddress { get; set; }

        [Required]
        [MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        public DateTime ShowDate { get; set; } // Ngày chiếu

        [Required]
        public DateTime ShowTime { get; set; } // Giờ chiếu

        // ===== SEAT INFO =====
        [Required]
        [MaxLength(10)]
        public string SeatLabel { get; set; } = string.Empty; // A1, B5...

        [Required]
        [MaxLength(20)]
        public string SeatType { get; set; } = string.Empty; // Standard/VIP/Couple

        [Required]
        public decimal Price { get; set; }

        // ===== USER INFO =====
        [Required]
        [MaxLength(100)]
        public string UserFullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserEmail { get; set; } = string.Empty;

        // ===== STATUS =====
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Active"; 
        // Active → Used (đã quét) / Cancelled / Expired

        // ===== TIMESTAMPS =====
        [Required]
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow; // Thời gian phát hành

        public DateTime? UsedAt { get; set; } // Thời gian quét vé (check-in)

        public DateTime? CancelledAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}