using System;

namespace PaymentService.Events.Messages
{
    /// <summary>
    /// 📤 Event gửi từ PaymentService → BookingService
    /// Khi payment bị refund (hoàn tiền)
    /// </summary>
    public class PaymentRefundedEvent
    {
        // ===== BOOKING INFO =====
        public int BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;

        // ===== PAYMENT INFO =====
        public int PaymentId { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentTransactionId { get; set; } = string.Empty;

        // ===== REFUND INFO =====
        public decimal RefundAmount { get; set; }
        public string RefundReason { get; set; } = string.Empty;
        public string RefundMethod { get; set; } = string.Empty;
        public string RefundedBy { get; set; } = string.Empty; // Admin userId

        // ===== METADATA =====
        public DateTime RefundedAt { get; set; } = DateTime.UtcNow;
        public string CorrelationId { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }
}