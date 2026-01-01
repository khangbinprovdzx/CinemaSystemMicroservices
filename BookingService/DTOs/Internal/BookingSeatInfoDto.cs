using System.Collections.Generic;

namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO thông tin seats của booking (cho ShowtimeService)
    /// </summary>
    public class BookingSeatInfoDto
    {
        public int BookingId { get; set; }
        public int ShowtimeId { get; set; }
        public List<SeatDetailDto> Seats { get; set; } = new();
    }
}