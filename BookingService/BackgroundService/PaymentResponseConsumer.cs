using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BookingService.Events.Messages;
using BookingService.Events.Handlers;
using BookingService.Infrastructure.RabbitMQ;

namespace BookingService.BackgroundServices
{
    /// <summary>
    /// Background Service lắng nghe Payment responses từ RabbitMQ
    /// Consume PaymentConfirmed và PaymentFailed events
    /// ✅ FIXED: Thêm JsonSerializerOptions để parse đúng
    /// </summary>
    public class PaymentResponseConsumer : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaymentResponseConsumer> _logger;
        private readonly RabbitMQConfiguration _config;
        private RabbitMQConsumer? _consumer;

        // ✅ FIX: JsonSerializerOptions cho deserialize
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,  // ✅ Case-insensitive
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,  // ✅ camelCase
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)  // ✅ Enum
            },
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public PaymentResponseConsumer(
            IServiceProvider serviceProvider,
            ILogger<PaymentResponseConsumer> logger,
            IOptions<RabbitMQConfiguration> config)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _config = config.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🎧 PaymentResponseConsumer starting...");

            try
            {
                // Đợi một chút để các services khác khởi động
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

                using var scope = _serviceProvider.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<RabbitMQConsumer>>();
                var configOptions = scope.ServiceProvider.GetRequiredService<IOptions<RabbitMQConfiguration>>();

                _consumer = new RabbitMQConsumer(configOptions, logger);

                _consumer.StartConsuming(
                    queueName: _config.PaymentResponseQueue,
                    routingKey: "payment.#",  // ✅ Match TẤT CẢ: payment.*, payment.refunded, etc.
                    onMessageReceived: async (message, correlationId) =>
                    {
                        await ProcessPaymentResponseAsync(message, correlationId);
                    });

                _logger.LogInformation(
                    "✅ PaymentResponseConsumer started, listening on queue: {Queue} with routing key: payment.#",
                    _config.PaymentResponseQueue);

                // Keep running until cancellation
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("🛑 PaymentResponseConsumer is stopping...");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Fatal error in PaymentResponseConsumer");
                throw;
            }
        }

        /// <summary>
        /// Xử lý payment response message
        /// ✅ FIXED: Parse với JsonSerializerOptions
        /// </summary>
        private async Task ProcessPaymentResponseAsync(string message, string correlationId)
        {
            try
            {
                _logger.LogInformation(
                    "📨 Processing payment response, CorrelationId: {CorrelationId}",
                    correlationId);

                // ✅ DEBUG: Log raw message
                _logger.LogDebug("📄 Raw message: {Message}", message);

                // ✅ FIX: Check by unique field FIRST before deserializing
                // PaymentRefundedEvent has "RefundAmount" field
                // PaymentConfirmedEvent has "PaidAmount" field
                // PaymentFailedEvent has "FailureReason" field

                // Try PaymentRefundedEvent FIRST (has RefundAmount)
                if (message.Contains("\"RefundAmount\"") || message.Contains("\"refundAmount\""))
                {
                    try
                    {
                        var refundedEvent = JsonSerializer.Deserialize<PaymentRefundedEvent>(
                            message, 
                            JsonOptions);

                        if (refundedEvent != null && refundedEvent.BookingId > 0)
                        {
                            _logger.LogInformation(
                                "✅ Parsed as PaymentRefundedEvent: BookingId={BookingId}, Amount={Amount}",
                                refundedEvent.BookingId, refundedEvent.RefundAmount);

                            await HandlePaymentRefundedAsync(refundedEvent);
                            return;
                        }
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogError(ex, "❌ Failed to parse as PaymentRefundedEvent");
                    }
                }

                // Try PaymentConfirmedEvent (has PaidAmount)
                if (message.Contains("\"PaidAmount\"") || message.Contains("\"paidAmount\""))
                {
                    try
                    {
                        var confirmedEvent = JsonSerializer.Deserialize<PaymentConfirmedEvent>(
                            message, 
                            JsonOptions);

                        if (confirmedEvent != null && confirmedEvent.BookingId > 0)
                        {
                            _logger.LogInformation(
                                "✅ Parsed as PaymentConfirmedEvent: BookingId={BookingId}",
                                confirmedEvent.BookingId);

                            await HandlePaymentConfirmedAsync(confirmedEvent);
                            return;
                        }
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogError(ex, "❌ Failed to parse as PaymentConfirmedEvent");
                    }
                }

                // Try PaymentFailedEvent (has FailureReason)
                if (message.Contains("\"FailureReason\"") || message.Contains("\"failureReason\""))
                {
                    try
                    {
                        var failedEvent = JsonSerializer.Deserialize<PaymentFailedEvent>(
                            message, 
                            JsonOptions);

                        if (failedEvent != null && failedEvent.BookingId > 0)
                        {
                            _logger.LogInformation(
                                "✅ Parsed as PaymentFailedEvent: BookingId={BookingId}, Reason={Reason}",
                                failedEvent.BookingId, failedEvent.FailureReason);

                            await HandlePaymentFailedAsync(failedEvent);
                            return;
                        }
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogError(ex, "❌ Failed to parse as PaymentFailedEvent");
                    }
                }

                _logger.LogWarning(
                    "⚠️ Unknown message format, CorrelationId: {CorrelationId}, Message: {Message}",
                    correlationId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error processing payment response, CorrelationId: {CorrelationId}",
                    correlationId);
                throw;
            }
        }

        /// <summary>
        /// ✅ NEW: Handle PaymentRefundedEvent
        /// </summary>
        private async Task HandlePaymentRefundedAsync(PaymentRefundedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<PaymentEventHandler>();

            await handler.HandlePaymentRefundedAsync(evt);
        }

        /// <summary>
        /// Handle PaymentConfirmedEvent
        /// </summary>
        private async Task HandlePaymentConfirmedAsync(PaymentConfirmedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<PaymentEventHandler>();

            await handler.HandlePaymentConfirmedAsync(evt);
        }

        /// <summary>
        /// Handle PaymentFailedEvent
        /// </summary>
        private async Task HandlePaymentFailedAsync(PaymentFailedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<PaymentEventHandler>();

            await handler.HandlePaymentFailedAsync(evt);
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            base.Dispose();
            _logger.LogInformation("✅ PaymentResponseConsumer disposed");
        }
    }
}