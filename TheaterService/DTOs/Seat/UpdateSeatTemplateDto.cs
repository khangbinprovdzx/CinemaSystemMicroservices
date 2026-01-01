using System.ComponentModel.DataAnnotations;

namespace TheaterService.DTOs.Seat
{
    /// <summary>
    /// DTO để cập nhật SeatTemplate (Admin)
    /// Thường dùng để đổi loại ghế (Normal → VIP) hoặc vô hiệu hóa ghế
    /// </summary>
    public class UpdateSeatTemplateDto
    {
        /// <summary>
        /// Đổi loại ghế
        /// </summary>
        public int? SeatTypeId { get; set; }

        /// <summary>
        /// Vô hiệu hóa ghế (bị hỏng, không dùng...)
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>
        /// Cập nhật vị trí X (cho layout phức tạp)
        /// </summary>
        public int? PositionX { get; set; }

        /// <summary>
        /// Cập nhật vị trí Y (cho layout phức tạp)
        /// </summary>
        public int? PositionY { get; set; }
    }
}