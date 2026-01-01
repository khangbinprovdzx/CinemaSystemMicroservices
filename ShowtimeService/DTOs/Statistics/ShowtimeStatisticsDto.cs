using System;

namespace ShowtimeService.DTOs.Statistics
{
    /// <summary>
    /// DTO thống kê suất chiếu
    /// </summary>
    public class ShowtimeStatisticsDto
    {
        public int TotalShowtimes { get; set; }
        public int ActiveShowtimes { get; set; }
        public int FinishedShowtimes { get; set; }
        public int CancelledShowtimes { get; set; }
        
        public int TotalSeatsAvailable { get; set; }
        public int TotalSeatsSold { get; set; }
        public int TotalSeatsReserved { get; set; }
        
        public decimal TotalRevenue { get; set; }
        public decimal AverageOccupancyRate { get; set; } // % lấp đầy trung bình
        public decimal AverageTicketPrice { get; set; }
        
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }
}