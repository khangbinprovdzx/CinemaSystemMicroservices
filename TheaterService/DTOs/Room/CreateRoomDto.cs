using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TheaterService.Enums;

namespace TheaterService.DTOs.Room
{
    /// <summary>
    /// DTO để tạo Room mới (Admin)
    /// Sau khi tạo Room sẽ tự động tạo SeatTemplates
    /// </summary>
    public class CreateRoomDto
    {
        [Required(ErrorMessage = "CinemaId không được để trống")]
        public int CinemaId { get; set; }

        [Required(ErrorMessage = "Tên phòng không được để trống")]
        [MaxLength(50, ErrorMessage = "Tên phòng không quá 50 ký tự")]
        public string RoomName { get; set; } = string.Empty;

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public RoomType RoomType { get; set; } // "2D", "3D", "IMAX", "4DX"

        [Required(ErrorMessage = "Số hàng ghế không được để trống")]
        [Range(1, 26, ErrorMessage = "Số hàng từ 1-26 (A-Z)")]
        public int RowCount { get; set; }

        [Required(ErrorMessage = "Số ghế mỗi hàng không được để trống")]
        [Range(1, 30, ErrorMessage = "Số ghế mỗi hàng từ 1-30")]
        public int SeatsPerRow { get; set; }

        /// <summary>
        /// SeatTypeId mặc định cho tất cả ghế khi tạo (thường là Normal = 1)
        /// </summary>
        [Required(ErrorMessage = "SeatTypeId mặc định không được để trống")]
        public int DefaultSeatTypeId { get; set; } = 1;
    }
}