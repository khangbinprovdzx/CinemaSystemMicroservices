namespace PaymentService.Infrastructure.RabbitMQ
{
    public class RabbitMQConfiguration
    {
        // ===== CONNECTION =====
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string VirtualHost { get; set; } = "/";

        // ===== EXCHANGE CONFIG =====
        public string ExchangeName { get; set; } = "cinema.exchange";
        public string ExchangeType { get; set; } = "topic";

        // ===== QUEUE CONFIG =====
        public string PaymentRequestQueue { get; set; } = "payment.request.queue";
        public string PaymentResponseQueue { get; set; } = "booking.payment.response.queue";

        // ===== ROUTING KEYS - Nested Object (từ appsettings.json) =====
        public RoutingKeysConfiguration RoutingKeys { get; set; } = new();

        // ===== HELPER PROPERTIES (để code dễ đọc) =====
        public string PaymentRequestedRoutingKey => RoutingKeys.Requested;
        public string PaymentConfirmedRoutingKey => RoutingKeys.Confirmed;
        public string PaymentFailedRoutingKey => RoutingKeys.Failed;
        public string PaymentRefundedRoutingKey => RoutingKeys.Refunded; // ✅ THÊM DÒNG NÀY

        // ===== SETTINGS =====
        public bool DurableQueues { get; set; } = true;
        public bool AutoAck { get; set; } = false;
        public ushort PrefetchCount { get; set; } = 10;
        public int RetryDelaySeconds { get; set; } = 5;
        public int MaxRetryAttempts { get; set; } = 3;
    }

    // ✅ THÊM NESTED CLASS (map với appsettings.json structure)
    public class RoutingKeysConfiguration
    {
        public string Requested { get; set; } = "payment.requested";
        public string Confirmed { get; set; } = "payment.confirmed";
        public string Failed { get; set; } = "payment.failed";
        public string Refunded { get; set; } = "payment.refunded"; // ✅ THÊM DÒNG NÀY
    }
}