namespace BookingService.DTOs.Statistics
{
    /// <summary>
    /// DTO doanh thu theo rạp
    /// </summary>
    public class CinemaRevenueDto
    {
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalTickets { get; set; }
        public decimal MarketShare { get; set; } // % so với tổng doanh thu
    }
}