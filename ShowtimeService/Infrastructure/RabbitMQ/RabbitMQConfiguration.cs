namespace ShowtimeService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// Cấu hình RabbitMQ cho ShowtimeService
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

        // ===== ROUTING KEYS =====
        /// <summary>
        /// Routing key khi ShowtimeService publish SeatsReleasedEvent
        /// → BookingService subscribe key này
        /// </summary>
        public string SeatsReleasedRoutingKey { get; set; } = "seats.released";

        // ===== ADVANCED SETTINGS =====
        public bool DurableQueues { get; set; } = true;
        public int RetryDelaySeconds { get; set; } = 5;
        public int MaxRetryAttempts { get; set; } = 3;
    }
}