using System;
using System.Collections.Generic;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO chi tiết đầy đủ cho Showtime
    /// </summary>
    public class ShowtimeDetailDto
    {
        public int ShowtimeId { get; set; }
        
        // Movie Info (từ MovieService)
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string? MoviePosterUrl { get; set; }
        public string? MovieBackdropUrl { get; set; }
        public int MovieDuration { get; set; }
        public string MovieRating { get; set; } = string.Empty;
        public string? MovieDescription { get; set; }
        public List<string> MovieGenres { get; set; } = new();
        
        // Theater Info (từ TheaterService)
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? CinemaAddress { get; set; }
        public string? CinemaPhoneNumber { get; set; }
        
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
        public decimal OccupancyRate { get; set; } // % lấp đầy
        
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}