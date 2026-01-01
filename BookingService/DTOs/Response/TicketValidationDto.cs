using System;

namespace BookingService.DTOs.Response
{
    /// <summary>
    /// DTO kết quả validate ticket (QR scan)
    /// </summary>
    public class TicketValidationDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ErrorCode { get; set; } // TICKET_NOT_FOUND, ALREADY_USED, EXPIRED...

        // Ticket Info (nếu valid)
        public int? TicketId { get; set; }
        public string? TicketCode { get; set; }
        public string? MovieTitle { get; set; }
        public string? CinemaName { get; set; }
        public string? RoomName { get; set; }
        public DateTime? ShowDate { get; set; }
        public DateTime? ShowTime { get; set; }
        public string? SeatLabel { get; set; }
        public string? UserFullName { get; set; }
        public string? Status { get; set; }
        public DateTime? UsedAt { get; set; }
    }
}