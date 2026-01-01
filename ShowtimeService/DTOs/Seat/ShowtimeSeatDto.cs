using System;

namespace ShowtimeService.DTOs.Seat
{
    /// <summary>
    /// DTO thông tin ghế trong suất chiếu
    /// </summary>
    public class ShowtimeSeatDto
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
        
        public DateTime? ReservedAt { get; set; }
        public DateTime? ReservedUntil { get; set; }
        public bool IsReservedByMe { get; set; } // User hiện tại đang giữ ghế này không
    }
}