using System.Collections.Generic;

namespace ShowtimeService.DTOs.External
{
    /// <summary>
    /// DTO layout ghế từ TheaterService
    /// </summary>
    public class SeatLayoutDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public int CinemaId { get; set; } 
        public string CinemaName { get; set; } = string.Empty; 
        public string RoomType { get; set; } = string.Empty; 
        public int TotalSeats { get; set; }
        public int RowCount { get; set; } 
        public int SeatsPerRow { get; set; } 
        public List<SeatTemplateDto> Seats { get; set; } = new();
    }

    public class SeatTemplateDto
    {
        public int SeatTemplateId { get; set; }
        public int RoomId { get; set; } 
        public string SeatRow { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public int SeatTypeId { get; set; } 
        public string SeatTypeName { get; set; } = string.Empty;
        public decimal ExtraPrice { get; set; }
        public string? ColorCode { get; set; }
        public string? Icon { get; set; }
        public bool IsActive { get; set; }
        public int PositionX { get; set; } 
        public int PositionY { get; set; } 
    }
}