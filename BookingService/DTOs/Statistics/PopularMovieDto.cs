namespace BookingService.DTOs.Statistics
{
    /// <summary>
    /// DTO phim phổ biến (nhiều booking nhất)
    /// </summary>
    public class PopularMovieDto
    {
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int TotalSeats { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}