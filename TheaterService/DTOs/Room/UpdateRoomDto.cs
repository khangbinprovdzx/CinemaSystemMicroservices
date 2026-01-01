using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TheaterService.Enums;

namespace TheaterService.DTOs.Room
{
    /// <summary>
    /// DTO để cập nhật Room (Admin)
    /// Không cho phép đổi RowCount/SeatsPerRow vì ảnh hưởng SeatTemplates
    /// </summary>
    public class UpdateRoomDto
    {
        [MaxLength(50, ErrorMessage = "Tên phòng không quá 50 ký tự")]
        public string? RoomName { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public RoomType? RoomType { get; set; }

        public bool? IsActive { get; set; }
    }
}