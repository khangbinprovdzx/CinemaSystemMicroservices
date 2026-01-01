using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Seat
{
    /// <summary>
    /// DTO request hủy giữ ghế
    /// </summary>
    public class ReleaseSeatsDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 ghế")]
        public List<int> SeatIds { get; set; } = new();
    }
}