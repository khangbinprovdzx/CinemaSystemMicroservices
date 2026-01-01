using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using UserService.Repositories.Interface;


namespace UserService.Services
{
    /// <summary>
    /// Background Service lắng nghe RabbitMQ để trả về thông tin User
    /// </summary>
    public class UserInfoConsumer : BackgroundService
    {
        private readonly ILogger<UserInfoConsumer> _logger;
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private IConnection? _connection;
        private RabbitMQ.Client.IModel? _channel;


        public UserInfoConsumer(
            ILogger<UserInfoConsumer> logger,
            IConfiguration configuration,
            IServiceScopeFactory serviceScopeFactory)
        {
            _logger = logger;
            _configuration = configuration;
            _serviceScopeFactory = serviceScopeFactory;
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            stoppingToken.ThrowIfCancellationRequested();

            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:Host"],
                Port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
                UserName = _configuration["RabbitMQ:Username"],
                Password = _configuration["RabbitMQ:Password"],
                ClientProvidedName = "UserService_Connection"
            };

            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                var queueName = _configuration["RabbitMQ:UserInfoQueue"] ?? "user_info_queue";
                
                _channel.QueueDeclare(
                    queue: queueName,
                    durable: false,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                var consumer = new EventingBasicConsumer(_channel);
                consumer.Received += async (model, ea) =>
                {
                    try
                    {
                        var body = ea.Body.ToArray();
                        var message = Encoding.UTF8.GetString(body);
                        
                        _logger.LogInformation($"📩 Received request: {message}");

                        // Deserialize request
                        var request = JsonSerializer.Deserialize<UserInfoRequestDto>(message);
                        
                        if (request == null || !request.UserIds.Any())
                        {
                            _logger.LogWarning("Invalid request: No UserIds");
                            return;
                        }

                        // Lấy thông tin users từ Database
                        var usersInfo = await GetUsersInfoAsync(request.UserIds);

                        // Serialize response
                        var responseJson = JsonSerializer.Serialize(usersInfo);
                        var responseBytes = Encoding.UTF8.GetBytes(responseJson);

                        // Trả về response
                        var replyProps = _channel.CreateBasicProperties();
                        replyProps.CorrelationId = ea.BasicProperties.CorrelationId;

                        _channel.BasicPublish(
                            exchange: string.Empty,
                            routingKey: ea.BasicProperties.ReplyTo,
                            basicProperties: replyProps,
                            body: responseBytes
                        );

                        _logger.LogInformation($"✅ Sent response for {usersInfo.Count} users (CorrelationId: {ea.BasicProperties.CorrelationId})");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing RabbitMQ message");
                    }
                };

                _channel.BasicConsume(queue: queueName, autoAck: true, consumer: consumer);
                
                _logger.LogInformation($"🐰 UserInfoConsumer started, listening on queue: {queueName}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start RabbitMQ consumer");
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Lấy thông tin users từ Database
        /// </summary>
        private async Task<List<UserInfoResponseDto>> GetUsersInfoAsync(List<int> userIds)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            var result = new List<UserInfoResponseDto>();

            foreach (var userId in userIds)
            {
                var user = await userRepository.GetUserByIdAsync(userId);
                if (user != null)
                {
                    result.Add(new UserInfoResponseDto
                    {
                        UserId = user.UserId,
                        FullName = user.FullName,
                        Avatar = user.Avatar // TODO: Thêm field Avatar vào User model nếu cần
                    });
                }
            }

            return result;
        }

        public override void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            base.Dispose();
            _logger.LogInformation("🔌 RabbitMQ connection closed");
        }
    }

    // DTO classes (tạo trong folder DTOs/RabbitMQ)
    public class UserInfoRequestDto
    {
        public List<int> UserIds { get; set; } = new List<int>();
    }

    public class UserInfoResponseDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Avatar { get; set; }
    }
}