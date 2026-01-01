using System;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BookingService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// RabbitMQ Publisher – gửi message từ BookingService lên RabbitMQ.
    /// ✅ FIXED: Thêm JsonSerializerOptions để serialize đúng format
    /// </summary>
    public class RabbitMQPublisher : IMessagePublisher, IDisposable
    {
        private readonly RabbitMQConfiguration _config;
        private readonly ILogger<RabbitMQPublisher> _logger;
        private IConnection? _connection;
        private IModel? _channel;
        private readonly object _lock = new();

        // ✅ FIX: JsonSerializerOptions cho serialize
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,  // ✅ camelCase output
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,  // ✅ Ignore null
            WriteIndented = false,  // ✅ Compact JSON
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)  // ✅ Enum as string
            }
        };

        public RabbitMQPublisher(
            IOptions<RabbitMQConfiguration> config,
            ILogger<RabbitMQPublisher> logger)
        {
            _config = config.Value;
            _logger = logger;
            InitializeRabbitMQ();
        }

        /// <summary>
        /// Khởi tạo connection và channel.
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

                _logger.LogInformation("✅ RabbitMQ Publisher initialized: {Exchange} ({Type})",
                    _config.ExchangeName, _config.ExchangeType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to initialize RabbitMQ Publisher");
                throw;
            }
        }

        public Task PublishAsync<T>(T message, string routingKey) where T : class =>
            PublishAsync(message, routingKey, Guid.NewGuid().ToString());

        public Task PublishAsync<T>(T message, string routingKey, string correlationId) where T : class
        {
            try
            {
                EnsureConnection();

                // ✅ FIX: Serialize với JsonOptions
                var json = JsonSerializer.Serialize(message, JsonOptions);
                var body = Encoding.UTF8.GetBytes(json);

                // ✅ DEBUG LOG (disable in production)
                _logger.LogDebug("📤 Publishing JSON: {Json}", json);

                var properties = _channel!.CreateBasicProperties();
                properties.Persistent = true;
                properties.CorrelationId = correlationId;
                properties.ContentType = "application/json";
                properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                properties.MessageId = Guid.NewGuid().ToString();

                lock (_lock)
                {
                    _channel.BasicPublish(
                        exchange: _config.ExchangeName,
                        routingKey: routingKey,
                        basicProperties: properties,
                        body: body);
                }

                _logger.LogInformation("📤 Published: {Type} → {RoutingKey}, CorrelationId={CorrelationId}",
                    typeof(T).Name, routingKey, correlationId);

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to publish message: {Type} → {RoutingKey}",
                    typeof(T).Name, routingKey);
                throw;
            }
        }

        private void EnsureConnection()
        {
            if (_channel == null || !_channel.IsOpen)
            {
                _logger.LogWarning("⚠️ RabbitMQ channel closed – reconnecting...");
                InitializeRabbitMQ();
            }
        }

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