// BookingService/DTOs/External/ShowtimeSeatDto.cs
using System;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO thông tin ghế từ ShowtimeService
    /// </summary>
    public class ShowtimeSeatDto
    {
        public int ShowtimeSeatId { get; set; }
        public int ShowtimeId { get; set; }
        public int SeatTemplateId { get; set; }
        
        // Seat Info
        public string SeatRow { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public string SeatLabel { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        
        // Pricing
        public decimal SeatExtraPrice { get; set; }
        public decimal FinalPrice { get; set; }
        
        // Status
        public string Status { get; set; } = string.Empty;
        public DateTime? ReservedAt { get; set; }
        public DateTime? ReservedUntil { get; set; }
        public bool IsReservedByMe { get; set; }
    }
}