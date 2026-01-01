using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using TheaterService.Enums;

namespace TheaterService.Models
{
    /// <summary>
    /// Phòng chiếu phim
    /// </summary>
    public class Room
    {
        [Key]
        public int RoomId { get; set; }

        [ForeignKey("Cinema")]
        public int CinemaId { get; set; }
        public Cinema? Cinema { get; set; }

        [Required, MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        /// <summary>
        /// Tổng số ghế trong phòng
        /// </summary>
        public int TotalSeats { get; set; }

        [MaxLength(50)]
        public RoomType RoomType { get; set; } // "2D", "3D", "IMAX", "4DX"...

        /// <summary>
        /// Số hàng ghế (VD: 10 hàng A-J)
        /// </summary>
        public int RowCount { get; set; }

        /// <summary>
        /// Số ghế mỗi hàng (VD: 12 ghế/hàng)
        /// </summary>
        public int SeatsPerRow { get; set; }

        /// <summary>
        /// Phòng còn sử dụng không?
        /// </summary>
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public ICollection<SeatTemplate>? SeatTemplates { get; set; }
    }
}