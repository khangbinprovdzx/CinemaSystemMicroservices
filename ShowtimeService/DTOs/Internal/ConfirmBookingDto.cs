using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Internal
{
    /// <summary>
    /// DTO xác nhận booking từ BookingService
    /// </summary>
    public class ConfirmBookingDto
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