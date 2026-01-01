using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Internal
{
    /// <summary>
    /// DTO hủy booking từ BookingService
    /// </summary>
    public class CancelBookingDto
    {
        [Required]
        public int BookingId { get; set; }

        [Required]
        [MinLength(1)]
        public List<int> SeatIds { get; set; } = new();
    }
}