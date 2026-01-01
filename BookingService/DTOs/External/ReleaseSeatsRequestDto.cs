using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO request release seats tới ShowtimeService (khi expire)
    /// </summary>
    public class ReleaseSeatsRequestDto
    {
        [Required]
        [MinLength(1)]
        public List<int> SeatIds { get; set; } = new();
    }
}