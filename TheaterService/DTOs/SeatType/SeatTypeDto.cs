namespace TheaterService.DTOs.SeatType
{
    /// <summary>
    /// DTO trả về thông tin SeatType
    /// </summary>
    public class SeatTypeDto
    {
        public int SeatTypeId { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal ExtraPrice { get; set; }
        public string? ColorCode { get; set; }
        public string? Icon { get; set; }
    }
}