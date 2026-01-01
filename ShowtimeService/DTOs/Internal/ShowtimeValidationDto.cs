using System;

namespace ShowtimeService.DTOs.Internal
{
    /// <summary>
    /// DTO validate showtime cho BookingService
    /// </summary>
    public class ShowtimeValidationDto
    {
        /// <summary>
        /// Suất chiếu có hợp lệ không
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Thông báo lỗi (nếu không hợp lệ)
        /// </summary>
        public string? ErrorMessage { get; set; }

        // Basic Info
        public int ShowtimeId { get; set; }
        public int? MovieId { get; set; }
        public string? MovieTitle { get; set; }
        public int? CinemaId { get; set; }
        public string? CinemaName { get; set; }
        public int? RoomId { get; set; }
        public string? RoomName { get; set; }
        
        // Timing
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        
        // Pricing & Status
        public decimal? BasePrice { get; set; }
        public string? Status { get; set; }
        
        // Seat Info
        public int? TotalSeats { get; set; }
        public int? AvailableSeats { get; set; }
        public int? ReservedSeats { get; set; }
        public int? SoldSeats { get; set; }
    }
}