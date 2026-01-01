using System;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO cơ bản cho Showtime (dùng trong list)
    /// </summary>
    public class ShowtimeDto
    {
        public int ShowtimeId { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string? MoviePosterUrl { get; set; }
        public int MovieDuration { get; set; } // phút
        public string MovieRating { get; set; } = string.Empty;
        
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? CinemaAddress { get; set; }
        
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal BasePrice { get; set; }
        public string Status { get; set; } = string.Empty;
        
        public int TotalSeats { get; set; }
        public int SoldSeats { get; set; }
        public int ReservedSeats { get; set; }
        public int AvailableSeats { get; set; }
        
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}