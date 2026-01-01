using System;

namespace BookingService.Events.Messages
{
    /// <summary>
    /// 📥 Event nhận từ PaymentService → BookingService
    /// Khi thanh toán thành công.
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
        public string? PaymentGatewayResponse { get; set; } // JSON response từ gateway

        // ===== METADATA =====
        public DateTime PaidAt { get; set; } = DateTime.UtcNow;
        public string CorrelationId { get; set; } = string.Empty; // Match với PaymentRequestedEvent
        public string? Notes { get; set; }
    }
}
