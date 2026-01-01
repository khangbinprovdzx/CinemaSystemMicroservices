using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs.Request
{
    /// <summary>
    /// DTO dùng cho admin xác nhận thanh toán thủ công
    /// </summary>
    public class ManualConfirmPaymentDto
    {
        /// <summary>
        /// Mã giao dịch (tùy chọn)
        /// </summary>
        [MaxLength(100)]
        public string? TransactionCode { get; set; }

        /// <summary>
        /// Phương thức thanh toán (bắt buộc)
        /// </summary>
        [Required(ErrorMessage = "Payment method là bắt buộc")]
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = string.Empty;

        /// <summary>
        /// Ghi chú (nếu có)
        /// </summary>
        [MaxLength(500)]
        public string? Notes { get; set; }
    }
}
