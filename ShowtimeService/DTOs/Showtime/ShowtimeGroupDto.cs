using System;
using System.Collections.Generic;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO group suất chiếu theo ngày/rạp
    /// </summary>
    public class ShowtimeGroupDto
    {
        public string GroupKey { get; set; } = string.Empty; // VD: "2025-01-15" hoặc "CGV Vincom"
        public string GroupName { get; set; } = string.Empty;
        public DateTime? GroupDate { get; set; }
        public List<ShowtimeDto> Showtimes { get; set; } = new();
    }
}