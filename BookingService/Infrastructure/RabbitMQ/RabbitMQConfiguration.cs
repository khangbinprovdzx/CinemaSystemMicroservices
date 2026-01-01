namespace BookingService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// Cấu hình RabbitMQ cho BookingService
    /// </summary>
    public class RabbitMQConfiguration
    {
        // ===== CONNECTION CONFIG =====
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string VirtualHost { get; set; } = "/";

        // ===== EXCHANGE CONFIG =====
        public string ExchangeName { get; set; } = "cinema.exchange";
        public string ExchangeType { get; set; } = "topic"; // topic, direct, fanout

        // ===== QUEUE CONFIG =====
        public string PaymentRequestQueue { get; set; } = "payment.request.queue";
        public string PaymentResponseQueue { get; set; } = "booking.payment.response.queue";

        // ===== ROUTING KEYS =====
        // Payment events (existing)
        public string PaymentRequestedRoutingKey { get; set; } = "payment.requested";
        public string PaymentConfirmedRoutingKey { get; set; } = "payment.confirmed";
        public string PaymentFailedRoutingKey { get; set; } = "payment.failed";
        public string PaymentRefundedRoutingKey { get; set; } = "payment.refunded";

        // ✅ NEW: Seats released event
        public string SeatsReleasedRoutingKey { get; set; } = "seats.released";

        // ===== ADVANCED SETTINGS =====
        public bool DurableQueues { get; set; } = true;
        public bool AutoAck { get; set; } = false;
        public ushort PrefetchCount { get; set; } = 10;
        public int RetryDelaySeconds { get; set; } = 5;
        public int MaxRetryAttempts { get; set; } = 3;
    }
}