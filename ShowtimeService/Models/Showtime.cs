using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShowtimeService.Models
{
    /// <summary>
    /// Suất chiếu phim
    /// </summary>
    public class Showtime
    {
        [Key]
        public int ShowtimeId { get; set; }

        /// <summary>
        /// ID phim (liên kết với MovieService)
        /// </summary>
        [Required]
        public int MovieId { get; set; }

        /// <summary>
        /// ID phòng chiếu (liên kết với TheaterService)
        /// </summary>
        [Required]
        public int RoomId { get; set; }

        /// <summary>
        /// ID rạp (denormalized để query nhanh hơn)
        /// </summary>
        [Required]
        public int CinemaId { get; set; }

        /// <summary>
        /// Thời gian bắt đầu
        /// </summary>
        [Required]
        public DateTime StartTime { get; set; }

        /// <summary>
        /// Thời gian kết thúc
        /// </summary>
        [Required]
        public DateTime EndTime { get; set; }

        /// <summary>
        /// Giá vé cơ bản (chưa tính phụ thu ghế)
        /// </summary>
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BasePrice { get; set; }

        /// <summary>
        /// Trạng thái: "Active", "Cancelled", "Finished", "ComingSoon"
        /// </summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        /// <summary>
        /// Tổng số ghế của suất chiếu này
        /// </summary>
        public int TotalSeats { get; set; }

        /// <summary>
        /// Số ghế đã bán
        /// </summary>
        public int SoldSeats { get; set; } = 0;

        /// <summary>
        /// Số ghế đang được giữ (reserved)
        /// </summary>
        public int ReservedSeats { get; set; } = 0;

        /// <summary>
        /// Số ghế còn trống
        /// </summary>
        public int AvailableSeats { get; set; }

        /// <summary>
        /// Ghi chú (VD: "Có phụ đề tiếng Việt", "Phiên bản IMAX")
        /// </summary>
        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public ICollection<ShowtimeSeat>? ShowtimeSeats { get; set; }
    }
}