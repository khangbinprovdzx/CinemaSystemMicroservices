using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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
    /// </summary>
    public class SeatsReleasedConsumer : BackgroundService
    {
        private readonly RabbitMQConsumer _consumer;
        private readonly SeatsReleasedEventHandler _eventHandler;
        private readonly RabbitMQConfiguration _config;
        private readonly ILogger<SeatsReleasedConsumer> _logger;

        public SeatsReleasedConsumer(
            IOptions<RabbitMQConfiguration> config,
            ILogger<SeatsReleasedConsumer> logger,
            ILogger<RabbitMQConsumer> consumerLogger,
            SeatsReleasedEventHandler eventHandler)
        {
            _config = config.Value;
            _logger = logger;
            _eventHandler = eventHandler;
            _consumer = new RabbitMQConsumer(config, consumerLogger);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🔓 Starting SeatsReleasedConsumer...");

            try
            {
                // ✅ Queue name for this consumer
                const string queueName = "booking.seats.released.queue";

                // ✅ Routing key to bind
                var routingKey = _config.SeatsReleasedRoutingKey; // "seats.released"

                _consumer.StartConsuming(
                    queueName: queueName,
                    routingKey: routingKey,
                    onMessageReceived: async (messageBody, correlationId) =>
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

                            // Handle event
                            await _eventHandler.HandleSeatsReleasedAsync(seatsReleasedEvent);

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
                    });

                _logger.LogInformation(
                    "✅ SeatsReleasedConsumer started: Queue={Queue}, RoutingKey={RoutingKey}",
                    queueName, routingKey);

                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to start SeatsReleasedConsumer");
                throw;
            }
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            base.Dispose();
        }
    }
}