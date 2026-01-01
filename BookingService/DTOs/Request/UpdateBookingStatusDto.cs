using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.Request
{
    /// <summary>
    /// DTO for Admin updating booking status
    /// ✅ UPDATED: Added optional PaymentStatus and PaymentMethod fields
    /// </summary>
    public class UpdateBookingStatusDto
    {
        [Required(ErrorMessage = "Status là bắt buộc")]
        [RegularExpression("^(Pending|Confirmed|Cancelled|Expired)$", 
            ErrorMessage = "Status chỉ được là: Pending, Confirmed, Cancelled, hoặc Expired")]
        public string Status { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "Lý do không được quá 500 ký tự")]
        public string? Reason { get; set; }


        [RegularExpression("^(Pending|Paid|Refunded|Failed)?$", 
            ErrorMessage = "PaymentStatus không hợp lệ. Chỉ chấp nhận: Pending, Paid, Refunded, Failed")]
        public string? PaymentStatus { get; set; }

        [RegularExpression("^(Cash|VNPay|Momo|ZaloPay|BankTransfer)?$",
            ErrorMessage = "PaymentMethod không hợp lệ. Chỉ chấp nhận: Cash, VNPay, Momo, ZaloPay, BankTransfer")]
        public string? PaymentMethod { get; set; }

        [MaxLength(100)]
        public string? PaymentTransactionId { get; set; }
    }
}