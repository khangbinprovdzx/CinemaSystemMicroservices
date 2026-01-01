using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO request reserve seats tới ShowtimeService
    /// </summary>
    public class ReserveSeatsRequestDto
    {
        [Required]
        [MinLength(1)]
        public List<int> SeatIds { get; set; } = new();

        [Range(5, 15, ErrorMessage = "Reservation time phải từ 5-15 phút")]
        public int ReservationMinutes { get; set; } = 10; // Default: 10 phút
    }
}
