namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO thông tin ghế đã reserve từ ShowtimeService
    /// </summary>
    public class ReservedSeatDto
    {
        public int ShowtimeSeatId { get; set; }
        public int ShowtimeId { get; set; }
        public int SeatTemplateId { get; set; }
        public string SeatRow { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public decimal SeatExtraPrice { get; set; }
        public decimal FinalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}