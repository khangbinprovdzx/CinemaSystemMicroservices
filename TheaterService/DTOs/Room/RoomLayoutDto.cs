using System.Collections.Generic;
using System.Text.Json.Serialization;
using TheaterService.DTOs.Seat;
using TheaterService.Enums;

namespace TheaterService.DTOs.Room
{
    /// <summary>
    /// DTO trả về layout đầy đủ của Room (danh sách ghế)
    /// </summary>
    public class RoomLayoutDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public RoomType RoomType { get; set; }
        public int TotalSeats { get; set; }
        public int RowCount { get; set; }
        public int SeatsPerRow { get; set; }
        public List<SeatTemplateDto> Seats { get; set; } = new();
    }
}