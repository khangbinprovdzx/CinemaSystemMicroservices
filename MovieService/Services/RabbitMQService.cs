using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MovieService.Services
{
    public class RabbitMQService : IDisposable
    {
        private readonly IConnection _connection;
        private RabbitMQ.Client.IModel? _channel;
        private readonly string _replyQueueName;
        private readonly ConcurrentDictionary<string, TaskCompletionSource<string>> _callbackMapper = new();
        private readonly ILogger<RabbitMQService> _logger;

        public RabbitMQService(IConfiguration configuration, ILogger<RabbitMQService> logger)
        {
            _logger = logger;
            
            var factory = new ConnectionFactory
            {
                HostName = configuration["RabbitMQ:Host"],
                Port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
                UserName = configuration["RabbitMQ:Username"],
                Password = configuration["RabbitMQ:Password"],
                ClientProvidedName = "MovieService_Connection"
            };

            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                // Tạo reply queue (để nhận response từ UserService)
                _replyQueueName = _channel.QueueDeclare().QueueName;

                // Lắng nghe reply queue
                var consumer = new EventingBasicConsumer(_channel);
                consumer.Received += (model, ea) =>
                {
                    if (!_callbackMapper.TryRemove(ea.BasicProperties.CorrelationId, out var tcs))
                        return;

                    var body = ea.Body.ToArray();
                    var response = Encoding.UTF8.GetString(body);
                    tcs.TrySetResult(response);
                };

                _channel.BasicConsume(consumer: consumer, queue: _replyQueueName, autoAck: true);
                
                _logger.LogInformation("✅ RabbitMQ connected successfully!");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to connect to RabbitMQ");
                throw;
            }
        }

        /// <summary>
        /// Gửi request và đợi reply từ UserService
        /// </summary>
        public async Task<TResponse?> CallAsync<TRequest, TResponse>(string queueName, TRequest request, int timeoutSeconds = 10)
        {
            var correlationId = Guid.NewGuid().ToString();
            var tcs = new TaskCompletionSource<string>();
            _callbackMapper[correlationId] = tcs;

            // Serialize request
            var message = JsonSerializer.Serialize(request);
            var body = Encoding.UTF8.GetBytes(message);

            // Tạo properties
            var props = _channel.CreateBasicProperties();
            props.CorrelationId = correlationId;
            props.ReplyTo = _replyQueueName;

            // Publish message
            _channel.BasicPublish(
                exchange: string.Empty,
                routingKey: queueName,
                basicProperties: props,
                body: body
            );

            _logger.LogInformation($"📤 Sent request to {queueName} with CorrelationId: {correlationId}");

            // Đợi response với timeout
            var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
            cancellationTokenSource.Token.Register(() =>
            {
                _callbackMapper.TryRemove(correlationId, out _);
                tcs.TrySetCanceled();
            });

            try
            {
                var responseJson = await tcs.Task;
                _logger.LogInformation($"📥 Received response for CorrelationId: {correlationId}");
                return JsonSerializer.Deserialize<TResponse>(responseJson);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning($"⏱️ Request timeout for CorrelationId: {correlationId}");
                return default;
            }
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            _logger.LogInformation("🔌 RabbitMQ connection closed");
        }
    }
}