using System;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BookingService.Infrastructure.RabbitMQ
{
    /// <summary>
    /// RabbitMQ Consumer — lắng nghe và xử lý message từ RabbitMQ.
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
        /// Bắt đầu lắng nghe queue chỉ định.
        /// </summary>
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

                        _logger.LogInformation("📥 Received from {Queue}, CorrelationId={CorrelationId}",
                            queueName, correlationId);

                        onMessageReceived(messageBody, correlationId);

                        _channel!.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);

                        _logger.LogInformation("✅ Message processed, CorrelationId={CorrelationId}", correlationId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Error processing message, CorrelationId={CorrelationId}, Message={Message}",
                            correlationId, messageBody);

                        _channel!.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
                    }
                };

                _channel!.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);

                _logger.LogInformation("✅ Started consuming queue: {Queue}, RoutingKey: {RoutingKey}",
                    queueName, routingKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to start consuming from {Queue}", queueName);
                throw;
            }
        }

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

                _channel.ExchangeDeclare(
                    exchange: _config.ExchangeName,
                    type: _config.ExchangeType,
                    durable: _config.DurableQueues,
                    autoDelete: false);

                _channel.QueueDeclare(
                    queue: queueName,
                    durable: _config.DurableQueues,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);

                _channel.QueueBind(
                    queue: queueName,
                    exchange: _config.ExchangeName,
                    routingKey: routingKey);

                _channel.BasicQos(prefetchSize: 0, prefetchCount: _config.PrefetchCount, global: false);

                _logger.LogInformation("✅ Consumer initialized: Queue={Queue}, RoutingKey={RoutingKey}",
                    queueName, routingKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to initialize RabbitMQ Consumer");
                throw;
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
                _logger.LogInformation("✅ RabbitMQ Consumer disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error disposing RabbitMQ Consumer");
            }
        }
    }
}
