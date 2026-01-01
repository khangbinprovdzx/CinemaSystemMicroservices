using System;

namespace ShowtimeService.DTOs.Statistics
{
    /// <summary>
    /// DTO tỷ lệ lấp đầy suất chiếu
    /// </summary>
    public class OccupancyDto
    {
        public int ShowtimeId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        
        public int TotalSeats { get; set; }
        public int SoldSeats { get; set; }
        public int ReservedSeats { get; set; }
        public int AvailableSeats { get; set; }
        
        public decimal OccupancyRate { get; set; } // %
        public string OccupancyLevel { get; set; } = string.Empty; // "Low", "Medium", "High", "Full"
    }
}