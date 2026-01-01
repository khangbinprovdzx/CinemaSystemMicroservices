using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.Request
{
    /// <summary>
    /// DTO hoàn tiền booking (Admin only)
    /// </summary>
    public class RefundBookingDto
    {
        [Required(ErrorMessage = "Số tiền hoàn là bắt buộc")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Số tiền hoàn phải lớn hơn 0")]
        public decimal RefundAmount { get; set; }

        [Required(ErrorMessage = "Lý do hoàn tiền là bắt buộc")]
        [MinLength(10, ErrorMessage = "Lý do hoàn tiền phải ít nhất 10 ký tự")]
        [MaxLength(500)]
        public string RefundReason { get; set; } = string.Empty;
    }
}
