using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TheaterService.Models
{
    /// <summary>
    /// Rạp chiếu phim (Cinema/Theater)
    /// </summary>
    public class Cinema
    {
        [Key]
        public int CinemaId { get; set; }

        [Required, MaxLength(100)]
        public string CinemaName { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Address { get; set; }

        [MaxLength(20)]
        public string? PhoneNumber { get; set; }

        public string? Description { get; set; }

        /// <summary>
        /// URL ảnh đại diện rạp
        /// </summary>
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Rạp còn hoạt động không?
        /// </summary>
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public ICollection<Room>? Rooms { get; set; }
    }
}