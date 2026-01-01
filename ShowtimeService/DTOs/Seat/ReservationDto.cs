using System;
using System.Collections.Generic;

namespace ShowtimeService.DTOs.Seat
{
    /// <summary>
    /// DTO thông tin reservation
    /// </summary>
    public class ReservationDto
    {
        public int ShowtimeId { get; set; }
        public List<ShowtimeSeatDto> ReservedSeats { get; set; } = new();
        public decimal TotalPrice { get; set; }
        public DateTime ReservedAt { get; set; }
        public DateTime ReservedUntil { get; set; }
        public int RemainingSeconds { get; set; } // Số giây còn lại
    }
}