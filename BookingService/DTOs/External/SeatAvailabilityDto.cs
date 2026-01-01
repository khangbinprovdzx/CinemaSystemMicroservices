using System.Collections.Generic;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO kiểm tra ghế available từ ShowtimeService
    /// </summary>
    public class SeatAvailabilityDto
    {
        public int ShowtimeId { get; set; }
        public bool AllSeatsAvailable { get; set; }
        public List<int> AvailableSeatIds { get; set; } = new();
        public List<int> UnavailableSeatIds { get; set; } = new();
        public Dictionary<int, string> SeatStatuses { get; set; } = new(); // SeatId -> Status
    }
}