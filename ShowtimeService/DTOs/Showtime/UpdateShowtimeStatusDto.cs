using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO cập nhật trạng thái suất chiếu (Staff/Admin only)
    /// </summary>
    public class UpdateShowtimeStatusDto
    {
        /// <summary>
        /// Trạng thái mới: "Active", "Cancelled", "Finished"
        /// </summary>
        [Required(ErrorMessage = "Status là bắt buộc")]
        [RegularExpression("^(Active|Cancelled|Finished)$", 
            ErrorMessage = "Status chỉ được là: Active, Cancelled, hoặc Finished")]
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Lý do thay đổi trạng thái (bắt buộc khi Cancel)
        /// </summary>
        [MaxLength(500, ErrorMessage = "Reason không vượt quá 500 ký tự")]
        public string? Reason { get; set; }
    }
}