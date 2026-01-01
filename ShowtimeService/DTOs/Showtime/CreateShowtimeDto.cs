using System;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO tạo Showtime mới
    /// </summary>
    public class CreateShowtimeDto
    {
        [Required(ErrorMessage = "MovieId không được để trống")]
        public int MovieId { get; set; }

        [Required(ErrorMessage = "RoomId không được để trống")]
        public int RoomId { get; set; }

        [Required(ErrorMessage = "Thời gian bắt đầu không được để trống")]
        public DateTime StartTime { get; set; }

        [Required(ErrorMessage = "Giá vé không được để trống")]
        [Range(0, 1000000, ErrorMessage = "Giá vé phải từ 0 đến 1,000,000")]
        public decimal BasePrice { get; set; }

        [MaxLength(500, ErrorMessage = "Ghi chú không quá 500 ký tự")]
        public string? Notes { get; set; }
    }
}