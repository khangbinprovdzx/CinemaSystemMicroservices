// ShowtimeService/DTOs/Internal/UserReservationSummaryDto.cs
using System;
using System.Collections.Generic;

namespace ShowtimeService.DTOs.Internal
{
    /// <summary>
    /// DTO tóm tắt reservation của user trong 1 showtime
    /// </summary>
    public class UserReservationSummaryDto
    {
        public int ShowtimeId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }
        
        public int ReservedSeatsCount { get; set; }
        public List<string> SeatLabels { get; set; } = new();
        public decimal TotalPrice { get; set; }
        
        public DateTime ReservedAt { get; set; }
        public DateTime ReservedUntil { get; set; }
        public int RemainingSeconds { get; set; }
    }
}