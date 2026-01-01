namespace BookingService.DTOs.Response
{
    /// <summary>
    /// DTO thông tin ghế trong booking
    /// </summary>
    public class BookingSeatDto
    {
        public int BookingDetailId { get; set; }
        public int ShowtimeSeatId { get; set; }
        public string SeatRow { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public decimal ExtraPrice { get; set; }
        public decimal FinalPrice { get; set; }
    }
}