using System;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO cập nhật Showtime
    /// </summary>
    public class UpdateShowtimeDto
    {
        public DateTime? StartTime { get; set; }

        [Range(0, 1000000, ErrorMessage = "Giá vé phải từ 0 đến 1,000,000")]
        public decimal? BasePrice { get; set; }

        [MaxLength(20, ErrorMessage = "Status không quá 20 ký tự")]
        public string? Status { get; set; }

        [MaxLength(500, ErrorMessage = "Ghi chú không quá 500 ký tự")]
        public string? Notes { get; set; }
    }
}