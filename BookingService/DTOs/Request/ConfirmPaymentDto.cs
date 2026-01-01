using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.Request
{
    /// <summary>
    /// DTO xác nhận thanh toán
    /// </summary>
    public class ConfirmPaymentDto
    {
        [Required(ErrorMessage = "Phương thức thanh toán là bắt buộc")]
        [MaxLength(50)]
        public string PaymentMethod { get; set; } = "Cash"; 
        // Cash, Card, VNPay, Momo, ZaloPay

        [MaxLength(100)]
        public string? PaymentTransactionId { get; set; } 
        // Transaction ID từ payment gateway (nếu thanh toán online)

        [MaxLength(500)]
        public string? PaymentResponse { get; set; } 
        // JSON response từ gateway (optional, for debugging)
    }
}