namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO chi tiết 1 ghế
    /// </summary>
    public class SeatDetailDto
    {
        public int ShowtimeSeatId { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public decimal FinalPrice { get; set; }
    }
}