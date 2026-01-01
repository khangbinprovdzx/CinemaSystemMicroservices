using System;

namespace TheaterService.DTOs.Cinema
{
    /// <summary>
    /// DTO trả về thông tin Cinema (dùng cho list và detail)
    /// </summary>
    public class CinemaDto
    {
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; }
        public int TotalRooms { get; set; } // Số phòng của rạp
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}