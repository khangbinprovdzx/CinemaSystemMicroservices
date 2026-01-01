using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs.Request
{
    /// <summary>
    /// DTO dùng cho admin thực hiện hoàn tiền thủ công
    /// </summary>
    public class ManualRefundDto
    {
        /// <summary>
        /// Số tiền hoàn lại (bắt buộc, phải > 0)
        /// </summary>
        [Required(ErrorMessage = "Refund amount là bắt buộc")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Refund amount phải lớn hơn 0")]
        public decimal RefundAmount { get; set; }

        /// <summary>
        /// Lý do hoàn tiền (bắt buộc, tối thiểu 10 ký tự)
        /// </summary>
        [Required(ErrorMessage = "Refund reason là bắt buộc")]
        [MinLength(10, ErrorMessage = "Lý do refund phải ít nhất 10 ký tự")]
        [MaxLength(500)]
        public string RefundReason { get; set; } = string.Empty;

        /// <summary>
        /// Phương thức hoàn tiền (Cash, Bank Transfer, Original method)
        /// </summary>
        [MaxLength(50)]
        public string? RefundMethod { get; set; }
    }
}
