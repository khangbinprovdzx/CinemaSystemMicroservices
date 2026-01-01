using System;

namespace BookingService.Events.Messages
{
    /// <summary>
    /// 📥 Event nhận từ PaymentService → BookingService
    /// Khi thanh toán thất bại.
    /// </summary>
    public class PaymentFailedEvent
    {
        // ===== BOOKING INFO =====
        public int BookingId { get; set; }
        public string UserId { get; set; } = string.Empty;

        // ===== PAYMENT INFO =====
        public string PaymentMethod { get; set; } = string.Empty;
        public string? PaymentTransactionId { get; set; }

        // ===== FAILURE INFO =====
        public string FailureReason { get; set; } = string.Empty;
        public string? ErrorCode { get; set; }
        public string? ErrorDetails { get; set; }
        public bool IsRetryable { get; set; } = false; // Có thể retry không?

        // ===== METADATA =====
        public DateTime FailedAt { get; set; } = DateTime.UtcNow;
        public string CorrelationId { get; set; } = string.Empty;
    }
}
