namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO callback từ Payment Gateway
    /// </summary>
    public class PaymentCallbackDto
    {
        public string TransactionId { get; set; } = string.Empty;
        public int BookingId { get; set; }
        public string PaymentStatus { get; set; } = string.Empty; // Success, Failed, Pending
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? ResponseCode { get; set; }
        public string? ResponseMessage { get; set; }
        public System.DateTime PaymentTime { get; set; }
    }
}