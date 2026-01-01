namespace BookingService.DTOs.Statistics
{
    /// <summary>
    /// DTO giờ cao điểm (nhiều booking nhất)
    /// </summary>
    public class PeakHourDto
    {
        public int Hour { get; set; } // 0-23
        public string TimeSlot { get; set; } = string.Empty; // "10:00-11:00"
        public int TotalBookings { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}