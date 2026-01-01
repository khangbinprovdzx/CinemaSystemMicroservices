using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShowtimeService.Models
{
    /// <summary>
    /// Ghế trong suất chiếu cụ thể
    /// </summary>
    public class ShowtimeSeat
    {
        [Key]
        public int ShowtimeSeatId { get; set; }

        [ForeignKey("Showtime")]
        [Required]
        public int ShowtimeId { get; set; }
        public Showtime? Showtime { get; set; }

        /// <summary>
        /// ID ghế template từ TheaterService
        /// </summary>
        [Required]
        public int SeatTemplateId { get; set; }

        /// <summary>
        /// Hàng ghế (A, B, C...) - denormalized để query nhanh
        /// </summary>
        [Required]
        [MaxLength(2)]
        public string SeatRow { get; set; } = string.Empty;

        /// <summary>
        /// Số ghế (1, 2, 3...)
        /// </summary>
        [Required]
        public int SeatNumber { get; set; }

        /// <summary>
        /// Label hiển thị (A1, B5...)
        /// </summary>
        [Required]
        [MaxLength(10)]
        public string SeatLabel { get; set; } = string.Empty;

        /// <summary>
        /// Loại ghế (Normal, VIP, Couple...)
        /// </summary>
        [Required]
        [MaxLength(50)]
        public string SeatType { get; set; } = "Normal";

        /// <summary>
        /// Giá phụ thu của loại ghế
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal SeatExtraPrice { get; set; } = 0;

        /// <summary>
        /// Giá cuối cùng = BasePrice + SeatExtraPrice
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal FinalPrice { get; set; }

        /// <summary>
        /// Trạng thái: "Available", "Reserved", "Sold", "Blocked"
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Available";

        /// <summary>
        /// Thời gian bắt đầu giữ ghế
        /// </summary>
        public DateTime? ReservedAt { get; set; }

        /// <summary>
        /// Thời gian hết hạn giữ ghế (thường 10 phút)
        /// </summary>
        public DateTime? ReservedUntil { get; set; }

        /// <summary>
        /// User đang giữ ghế này (lấy từ JWT)
        /// </summary>
        [MaxLength(450)]
        public string? ReservedByUserId { get; set; }

        /// <summary>
        /// ID booking khi đã thanh toán (liên kết với BookingService)
        /// </summary>
        public int? BookingId { get; set; }

        /// <summary>
        /// Thời gian bán ghế
        /// </summary>
        public DateTime? SoldAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}