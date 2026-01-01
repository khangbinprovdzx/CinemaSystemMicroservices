namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO request tạo QR code
    /// </summary>
    public class QRCodeGenerationDto
    {
        public string TicketCode { get; set; } = string.Empty;
        public int TicketId { get; set; }
        public int BookingId { get; set; }
        public int ShowtimeId { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
    }
}