using System;

namespace PaymentService.Events.Messages
{
    /// <summary>
    /// Event gửi từ PaymentService → BookingService
    /// Khi thanh toán thành công
    /// </summary>
    public class PaymentConfirmedEvent
    {
        // ===== BOOKING INFO =====
        public int BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;

        // ===== PAYMENT INFO =====
        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentTransactionId { get; set; } = string.Empty;
        public decimal PaidAmount { get; set; }
        public string? PaymentGatewayResponse { get; set; }

        // ===== METADATA =====
        public DateTime PaidAt { get; set; } = DateTime.UtcNow;
        public string CorrelationId { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }
}
