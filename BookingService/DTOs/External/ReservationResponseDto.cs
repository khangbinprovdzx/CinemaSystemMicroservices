using System;
using System.Collections.Generic;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO response reserve seats từ ShowtimeService
    /// </summary>
    public class ReservationResponseDto
    {
        public int ShowtimeId { get; set; }
        public List<ReservedSeatDto> ReservedSeats { get; set; } = new();
        public decimal TotalPrice { get; set; }
        public DateTime ReservedAt { get; set; }
        public DateTime ReservedUntil { get; set; }
        public int RemainingSeconds { get; set; }
    }
}