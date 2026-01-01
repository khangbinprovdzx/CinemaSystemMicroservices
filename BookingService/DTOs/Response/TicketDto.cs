using System;

namespace BookingService.DTOs.Response
{
    /// <summary>
    /// DTO thông tin vé
    /// </summary>
    public class TicketDto
    {
        public int TicketId { get; set; }
        public int BookingId { get; set; }
        public string TicketCode { get; set; } = string.Empty;
        public string QRCode { get; set; } = string.Empty; // Base64 image hoặc URL

        // Showtime Info (snapshot)
        public int ShowtimeId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string? MoviePosterUrl { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? CinemaAddress { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }
        public DateTime ShowTime { get; set; }

        // Seat Info
        public string SeatLabel { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public decimal Price { get; set; }

        // User Info
        public string UserFullName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;

        // Status
        public string Status { get; set; } = string.Empty; // Active/Used/Cancelled/Expired
        public DateTime IssuedAt { get; set; }
        public DateTime? UsedAt { get; set; }
    }
}