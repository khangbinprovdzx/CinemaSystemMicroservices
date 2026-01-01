using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO request cancel booking tới ShowtimeService
    /// </summary>
    public class CancelBookingRequestDto
    {
        [Required]
        public int BookingId { get; set; }

        [Required]
        [MinLength(1)]
        public List<int> SeatIds { get; set; } = new();
    }
}