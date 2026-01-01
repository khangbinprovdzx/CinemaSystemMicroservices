using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.Request
{
    /// <summary>
    /// DTO hủy booking
    /// </summary>
    public class CancelBookingDto
    {
        [Required(ErrorMessage = "Lý do hủy là bắt buộc")]
        [MinLength(10, ErrorMessage = "Lý do hủy phải ít nhất 10 ký tự")]
        [MaxLength(500)]
        public string CancelReason { get; set; } = string.Empty;
    }
}