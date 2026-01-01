using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO request confirm booking tới ShowtimeService
    /// </summary>
    public class ConfirmBookingRequestDto
    {
        [Required]
        public int BookingId { get; set; }

        [Required]
        [MinLength(1)]
        public List<int> SeatIds { get; set; } = new();

        [Required]
        public string UserId { get; set; } = string.Empty;
    }
}