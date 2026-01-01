using System;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace PaymentService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// RabbitMQ Consumer - Đảm nhiệm nhận và xử lý message từ RabbitMQ
    /// </summary>
    public class RabbitMQConsumer : IDisposable
    {
        private readonly RabbitMQConfiguration _config;
        private readonly ILogger<RabbitMQConsumer> _logger;
        private IConnection? _connection;
        private IModel? _channel;

        public RabbitMQConsumer(
            IOptions<RabbitMQConfiguration> config,
            ILogger<RabbitMQConsumer> logger)
        {
            _config = config.Value;
            _logger = logger;
        }

        /// <summary>
        /// Bắt đầu consume message từ queue
        /// </summary>
        /// <param name="queueName">Tên queue</param>
        /// <param name="routingKey">Routing key để bind</param>
        /// <param name="onMessageReceived">Action xử lý message</param>
        public void StartConsuming(
            string queueName,
            string routingKey,
            Action<string, string> onMessageReceived)
        {
            try
            {
                InitializeRabbitMQ(queueName, routingKey);

                var consumer = new EventingBasicConsumer(_channel);

                consumer.Received += (model, ea) =>
                {
                    var correlationId = ea.BasicProperties?.CorrelationId ?? "unknown";
                    string? messageBody = null;

                    try
                    {
                        var body = ea.Body.ToArray();
                        messageBody = Encoding.UTF8.GetString(body);

                        _logger.LogInformation(
                            "📥 Received from {Queue}, CorrelationId: {CorrelationId}",
                            queueName, correlationId);

                        onMessageReceived(messageBody, correlationId);

                        _channel!.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);

                        _logger.LogInformation(
                            "✅ Message processed, CorrelationId: {CorrelationId}",
                            correlationId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "❌ Error processing message, CorrelationId: {CorrelationId}",
                            correlationId);

                        _channel!.BasicNack(
                            deliveryTag: ea.DeliveryTag,
                            multiple: false,
                            requeue: false);
                    }
                };

                _channel!.BasicConsume(
                    queue: queueName,
                    autoAck: false,
                    consumer: consumer);

                _logger.LogInformation(
                    "✅ Started consuming: {Queue}, RoutingKey: {RoutingKey}",
                    queueName, routingKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to start consuming");
                throw;
            }
        }

        /// <summary>
        /// Khởi tạo kết nối, channel và bind queue
        /// </summary>
        private void InitializeRabbitMQ(string queueName, string routingKey)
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

                // Declare exchange
                _channel.ExchangeDeclare(
                    exchange: _config.ExchangeName,
                    type: _config.ExchangeType,
                    durable: _config.DurableQueues,
                    autoDelete: false);

                // Declare queue
                _channel.QueueDeclare(
                    queue: queueName,
                    durable: _config.DurableQueues,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);

                // Bind queue với routing key
                _channel.QueueBind(
                    queue: queueName,
                    exchange: _config.ExchangeName,
                    routingKey: routingKey);

                // QoS
                _channel.BasicQos(
                    prefetchSize: 0,
                    prefetchCount: _config.PrefetchCount,
                    global: false);

                _logger.LogInformation(
                    "✅ RabbitMQ Consumer initialized: {Queue}",
                    queueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to initialize RabbitMQ Consumer");
                throw;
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
                _logger.LogInformation("✅ RabbitMQ Consumer disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error disposing RabbitMQ Consumer");
            }
        }
    }
}
