using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingService.Models
{
    /// <summary>
    /// BookingDetail - Chi tiết từng ghế trong booking
    /// </summary>
    public class BookingDetail
    {
        [Key]
        public int BookingDetailId { get; set; }

        [Required]
        public int BookingId { get; set; }

        [ForeignKey(nameof(BookingId))]
        public Booking Booking { get; set; } = null!;

        // ===== SEAT INFO (từ ShowtimeService) =====
        [Required]
        public int ShowtimeSeatId { get; set; } // ID ghế trong ShowtimeSeats table

        // Snapshot data (để hiển thị khi ShowtimeService thay đổi)
        [Required]
        [MaxLength(10)]
        public string SeatRow { get; set; } = string.Empty; // A, B, C...

        [Required]
        public int SeatNumber { get; set; } // 1, 2, 3...

        [Required]
        [MaxLength(10)]
        public string SeatLabel { get; set; } = string.Empty; // A1, B5, C10...

        [Required]
        [MaxLength(20)]
        public string SeatType { get; set; } = "Standard"; // Standard, VIP, Couple

        // ===== PRICING =====
        [Required]
        public decimal BasePrice { get; set; } // Giá cơ bản

        [Required]
        public decimal ExtraPrice { get; set; } // Phụ thu (VIP/Couple)

        [Required]
        public decimal FinalPrice { get; set; } // Tổng = Base + Extra

        // ===== TIMESTAMPS =====
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}