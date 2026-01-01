using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Seat
{
    /// <summary>
    /// DTO request giữ ghế
    /// </summary>
    public class ReserveSeatsDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất 1 ghế")]
        public List<int> SeatIds { get; set; } = new();
        
        /// <summary>
        /// Thời gian giữ ghế (phút), mặc định 10 phút
        /// </summary>
        [Range(5, 15, ErrorMessage = "Thời gian giữ ghế từ 5-15 phút")]
        public int ReservationMinutes { get; set; } = 10;
    }
}