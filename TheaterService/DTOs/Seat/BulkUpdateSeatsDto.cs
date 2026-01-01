using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TheaterService.DTOs.Seat
{
    /// <summary>
    /// DTO để cập nhật nhiều ghế cùng lúc (Admin)
    /// VD: Đổi toàn bộ hàng F thành VIP
    /// </summary>
    public class BulkUpdateSeatsDto
    {
        [Required]
        public List<int> SeatTemplateIds { get; set; } = new();

        /// <summary>
        /// Đổi sang SeatTypeId mới
        /// </summary>
        public int? NewSeatTypeId { get; set; }

        /// <summary>
        /// Vô hiệu hóa/kích hoạt
        /// </summary>
        public bool? IsActive { get; set; }
    }
}