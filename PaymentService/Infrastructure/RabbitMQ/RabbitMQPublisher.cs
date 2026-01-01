using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace PaymentService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// RabbitMQ Publisher - Đảm nhiệm publish message lên RabbitMQ
    /// </summary>
    public class RabbitMQPublisher : IMessagePublisher, IDisposable
    {
        private readonly RabbitMQConfiguration _config;
        private readonly ILogger<RabbitMQPublisher> _logger;
        private IConnection? _connection;
        private IModel? _channel;
        private readonly object _lock = new object();

        public RabbitMQPublisher(
            IOptions<RabbitMQConfiguration> config,
            ILogger<RabbitMQPublisher> logger)
        {
            _config = config.Value;
            _logger = logger;
            InitializeRabbitMQ();
        }

        /// <summary>
        /// Khởi tạo kết nối và channel RabbitMQ
        /// </summary>
        private void InitializeRabbitMQ()
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _config.HostName,
                    Port = _config.Port,
                    UserName = _config.UserName,
                    Password = _config.Password,
                    VirtualHost = _config.VirtualHost,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                _channel.ExchangeDeclare(
                    exchange: _config.ExchangeName,
                    type: _config.ExchangeType,
                    durable: _config.DurableQueues,
                    autoDelete: false);

                _logger.LogInformation(
                    "✅ RabbitMQ Publisher initialized: {Exchange}",
                    _config.ExchangeName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to initialize RabbitMQ Publisher");
                throw;
            }
        }

        /// <summary>
        /// Publish message với routing key (tự tạo CorrelationId)
        /// </summary>
        public Task PublishAsync<T>(T message, string routingKey) where T : class
        {
            return PublishAsync(message, routingKey, Guid.NewGuid().ToString());
        }

        /// <summary>
        /// Publish message với routing key và CorrelationId
        /// </summary>
        public Task PublishAsync<T>(T message, string routingKey, string correlationId) where T : class
        {
            try
            {
                _logger.LogWarning("🔍 DEBUG - Starting to publish {Type} to {RoutingKey}", typeof(T).Name, routingKey);
                
                EnsureConnection();

                var json = JsonSerializer.Serialize(message);
                _logger.LogWarning("🔍 DEBUG - Serialized JSON: {Json}", json);
                
                var body = Encoding.UTF8.GetBytes(json);
                _logger.LogWarning("🔍 DEBUG - Body size: {Size} bytes", body.Length);

                var properties = _channel!.CreateBasicProperties();
                properties.Persistent = true;
                properties.CorrelationId = correlationId;
                properties.ContentType = "application/json";
                properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                properties.MessageId = Guid.NewGuid().ToString();

                _logger.LogWarning("🔍 DEBUG - About to publish to exchange: {Exchange}, routingKey: {RoutingKey}", 
                    _config.ExchangeName, routingKey);

                lock (_lock)
                {
                    _channel.BasicPublish(
                        exchange: _config.ExchangeName,
                        routingKey: routingKey,
                        basicProperties: properties,
                        body: body);
                }

                _logger.LogInformation(
                    "📤 Published: {Type} → {RoutingKey}, CorrelationId: {CorrelationId}",
                    typeof(T).Name, routingKey, correlationId);

                _logger.LogInformation(
                    "📤 Event Details: {@Message}", message);

                _logger.LogWarning("✅ DEBUG - Publish completed successfully");

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to publish message. Type={Type}, RoutingKey={RoutingKey}, CorrelationId={CorrelationId}", 
                    typeof(T).Name, routingKey, correlationId);
                throw;
            }
        }

        /// <summary>
        /// Đảm bảo channel đang mở, nếu đóng thì reconnect
        /// </summary>
        private void EnsureConnection()
        {
            if (_channel == null || !_channel.IsOpen)
            {
                _logger.LogWarning("⚠️ RabbitMQ channel closed, reconnecting...");
                InitializeRabbitMQ();
            }
        }

        /// <summary>
        /// Dispose connection & channel
        /// </summary>
        public void Dispose()
        {
            try
            {
                _channel?.Close();
                _channel?.Dispose();
                _connection?.Close();
                _connection?.Dispose();
                _logger.LogInformation("✅ RabbitMQ Publisher disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error disposing RabbitMQ Publisher");
            }
        }
    }
}
