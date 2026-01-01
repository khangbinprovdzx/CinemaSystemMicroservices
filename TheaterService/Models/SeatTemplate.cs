using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TheaterService.Models
{
    /// <summary>
    /// Template ghế của phòng chiếu (Layout cố định)
    /// Đây là cấu trúc vật lý của phòng, không thay đổi theo suất chiếu
    /// VD: Phòng 1 có ghế A1, A2, B1, B2... (cố định)
    /// </summary>
    public class SeatTemplate
    {
        [Key]
        public int SeatTemplateId { get; set; }

        [ForeignKey("Room")]
        public int RoomId { get; set; }
        public Room? Room { get; set; }

        /// <summary>
        /// Hàng ghế (A, B, C, D...)
        /// </summary>
        [Required, MaxLength(2)]
        public string SeatRow { get; set; } = string.Empty;

        /// <summary>
        /// Số ghế trong hàng (1, 2, 3...)
        /// </summary>
        public int SeatNumber { get; set; }

        [ForeignKey("SeatType")]
        public int SeatTypeId { get; set; }
        public SeatType? SeatType { get; set; }

        /// <summary>
        /// Ghế có tồn tại không? 
        /// False = Ghế bị gỡ bỏ, hỏng vĩnh viễn, hoặc không có ghế ở vị trí này
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Tọa độ X để render UI (optional - dùng cho layout phức tạp)
        /// </summary>
        public int? PositionX { get; set; }

        /// <summary>
        /// Tọa độ Y để render UI (optional - dùng cho layout phức tạp)
        /// </summary>
        public int? PositionY { get; set; }
    }
}