using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Internal
{
    public class ResetTimerDto
    {
        [Required]
        public List<int> SeatIds { get; set; } = new();

        [Required]
        [Range(5, 15)]
        public int NewMinutes { get; set; }
        public string UserId { get; set; } = null!;
    }
}