namespace TheaterService.DTOs.Seat
{
    /// <summary>
    /// DTO trả về thông tin SeatTemplate
    /// </summary>
    public class SeatTemplateDto
    {
        public int SeatTemplateId { get; set; }
        public int RoomId { get; set; }
        public string SeatRow { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public string SeatLabel { get; set; } = string.Empty; // "A1", "B5"...
        public int SeatTypeId { get; set; }
        public string SeatTypeName { get; set; } = string.Empty;
        public decimal ExtraPrice { get; set; }
        public string? ColorCode { get; set; }
        public string? Icon { get; set; }
        public bool IsActive { get; set; }
        public int? PositionX { get; set; }
        public int? PositionY { get; set; }
    }
}