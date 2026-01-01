using System;
using System.Text.Json.Serialization;
using TheaterService.Enums;

namespace TheaterService.DTOs.Room
{
    /// <summary>
    /// DTO trả về thông tin Room
    /// </summary>
    public class RoomDto
    {
        public int RoomId { get; set; }
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public int TotalSeats { get; set; }
        
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public RoomType RoomType { get; set; }
        public int RowCount { get; set; }
        public int SeatsPerRow { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}