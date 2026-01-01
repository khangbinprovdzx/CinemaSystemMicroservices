using System;
using System.Collections.Generic;

namespace BookingService.DTOs.External
{
    /// <summary>
    /// DTO thông tin showtime từ ShowtimeService
    /// </summary>
    public class ShowtimeInfoDto
    {
        public int ShowtimeId { get; set; }

        // Movie Info
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string? MoviePosterUrl { get; set; }
        public string? MovieBackdropUrl { get; set; }
        public int MovieDuration { get; set; }
        public string MovieRating { get; set; } = string.Empty;
        public string? MovieDescription { get; set; }
        public List<string> MovieGenres { get; set; } = new();

        // Theater Info
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? CinemaAddress { get; set; }

        // Showtime Info
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal BasePrice { get; set; }
        public string Status { get; set; } = string.Empty;

        // Seat Stats
        public int TotalSeats { get; set; }
        public int SoldSeats { get; set; }
        public int ReservedSeats { get; set; }
        public int AvailableSeats { get; set; }
    }
}