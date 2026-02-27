using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BookingService.Infrastructure.RabbitMQ;
using BookingService.Events.Messages;
using BookingService.Events.Handlers;

namespace BookingService.BackgroundServices
{
    /// <summary>
    /// Background service lắng nghe SeatsReleasedEvent từ ShowtimeService
    /// ✅ FIXED: Sử dụng IServiceProvider để resolve scoped service
    /// </summary>
    public class SeatsReleasedConsumer : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly RabbitMQConfiguration _config;
        private readonly ILogger<SeatsReleasedConsumer> _logger;
        private RabbitMQConsumer? _consumer;

        public SeatsReleasedConsumer(
            IServiceProvider serviceProvider,
            IOptions<RabbitMQConfiguration> config,
            ILogger<SeatsReleasedConsumer> logger)
        {
            _serviceProvider = serviceProvider;
            _config = config.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🔓 Starting SeatsReleasedConsumer...");

            try
            {
                // Đợi một chút để các services khác khởi động
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

                // Tạo scope để lấy RabbitMQConsumer logger
                using var scope = _serviceProvider.CreateScope();
                var consumerLogger = scope.ServiceProvider.GetRequiredService<ILogger<RabbitMQConsumer>>();
                var configOptions = scope.ServiceProvider.GetRequiredService<IOptions<RabbitMQConfiguration>>();

                _consumer = new RabbitMQConsumer(configOptions, consumerLogger);

                // Queue name for this consumer
                const string queueName = "booking.seats.released.queue";

                // Routing key to bind
                var routingKey = _config.SeatsReleasedRoutingKey; // "seats.released"

                _consumer.StartConsuming(
                    queueName: queueName,
                    routingKey: routingKey,
                    onMessageReceived: async (messageBody, correlationId) =>
                    {
                        await ProcessSeatsReleasedEventAsync(messageBody, correlationId);
                    });

                _logger.LogInformation(
                    "✅ SeatsReleasedConsumer started: Queue={Queue}, RoutingKey={RoutingKey}",
                    queueName, routingKey);

                // Keep running until cancellation
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("🛑 SeatsReleasedConsumer is stopping...");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to start SeatsReleasedConsumer");
                throw;
            }
        }

        /// <summary>
        /// Xử lý SeatsReleasedEvent
        /// ✅ Tạo scope mới để resolve scoped service
        /// </summary>
        private async Task ProcessSeatsReleasedEventAsync(string messageBody, string correlationId)
        {
            try
            {
                _logger.LogInformation(
                    "📥 Received SeatsReleasedEvent, CorrelationId={CorrelationId}",
                    correlationId);

                // Deserialize event
                var seatsReleasedEvent = JsonSerializer.Deserialize<SeatsReleasedEvent>(
                    messageBody,
                    new JsonSerializerOptions 
                    { 
                        PropertyNameCaseInsensitive = true 
                    });

                if (seatsReleasedEvent == null)
                {
                    _logger.LogError("❌ Failed to deserialize SeatsReleasedEvent");
                    return;
                }

                // ✅ Tạo scope mới để resolve scoped service
                using var scope = _serviceProvider.CreateScope();
                var eventHandler = scope.ServiceProvider.GetRequiredService<SeatsReleasedEventHandler>();

                // Handle event
                await eventHandler.HandleSeatsReleasedAsync(seatsReleasedEvent);

                _logger.LogInformation(
                    "✅ SeatsReleasedEvent processed successfully, CorrelationId={CorrelationId}",
                    correlationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error processing SeatsReleasedEvent, CorrelationId={CorrelationId}",
                    correlationId);
                throw; // Trigger NACK
            }
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            base.Dispose();
            _logger.LogInformation("✅ SeatsReleasedConsumer disposed");
        }
    }
}