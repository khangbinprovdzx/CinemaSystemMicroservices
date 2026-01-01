using System;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO filter suất chiếu
    /// </summary>
    public class ShowtimeFilterDto
    {
        public int? MovieId { get; set; }
        public int? CinemaId { get; set; }
        public int? RoomId { get; set; }
        public DateTime? Date { get; set; } // Lọc theo ngày cụ thể
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; } // "Active", "Cancelled", "Finished"
        public bool? HasAvailableSeats { get; set; } // Chỉ lấy suất còn ghế
        
        // Pagination
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}