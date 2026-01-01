using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO tạo hàng loạt suất chiếu
    /// </summary>
    public class BulkCreateShowtimeDto
    {
        [Required]
        public int MovieId { get; set; }

        [Required]
        public int RoomId { get; set; }

        [Required]
        public decimal BasePrice { get; set; }

        /// <summary>
        /// Danh sách thời gian bắt đầu
        /// VD: ["2025-01-15 10:00", "2025-01-15 14:00", "2025-01-15 18:00"]
        /// </summary>
        [Required]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 thời gian")]
        public List<DateTime> StartTimes { get; set; } = new();

        public string? Notes { get; set; }
    }
}