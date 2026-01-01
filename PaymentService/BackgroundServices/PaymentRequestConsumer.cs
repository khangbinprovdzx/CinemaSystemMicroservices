using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Events.Messages;
using PaymentService.Events.Handlers;
using PaymentService.Infrastructure.RabbitMQ;

namespace PaymentService.BackgroundServices
{
    /// <summary>
    /// Background Service lắng nghe PaymentRequestedEvent từ BookingService
    /// ✅ FIXED: Thêm JsonSerializerOptions để parse đúng DateTime và List<string>
    /// </summary>
    public class PaymentRequestConsumer : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaymentRequestConsumer> _logger;
        private readonly RabbitMQConfiguration _config;
        private RabbitMQConsumer? _consumer;

        // ✅ FIX: Tạo static JsonSerializerOptions để reuse
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,  // ✅ Cho phép case-insensitive
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,  // ✅ camelCase từ JS
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)  // ✅ Enum
            },
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,  // ✅ Ignore null
            WriteIndented = false  // ✅ Compact JSON
        };

        public PaymentRequestConsumer(
            IServiceProvider serviceProvider,
            ILogger<PaymentRequestConsumer> logger,
            IOptions<RabbitMQConfiguration> config)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _config = config.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🎧 PaymentRequestConsumer starting...");

            try
            {
                // Delay để chờ các service khác khởi động
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

                using var scope = _serviceProvider.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<RabbitMQConsumer>>();
                var configOptions = scope.ServiceProvider.GetRequiredService<IOptions<RabbitMQConfiguration>>();

                _consumer = new RabbitMQConsumer(configOptions, logger);

                // Bắt đầu consume từ queue
                _consumer.StartConsuming(
                    queueName: _config.PaymentRequestQueue,
                    routingKey: _config.PaymentRequestedRoutingKey,
                    onMessageReceived: async (message, correlationId) =>
                    {
                        await ProcessPaymentRequestAsync(message, correlationId);
                    });

                _logger.LogInformation(
                    "✅ PaymentRequestConsumer started, listening on queue: {Queue}",
                    _config.PaymentRequestQueue);

                // Keep service running
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("🛑 PaymentRequestConsumer stopping due to cancellation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Fatal error in PaymentRequestConsumer");
                throw;
            }
        }

        /// <summary>
        /// Xử lý từng payment request message
        /// ✅ FIXED: Thêm JsonSerializerOptions và log chi tiết
        /// </summary>
        private async Task ProcessPaymentRequestAsync(string message, string correlationId)
        {
            try
            {
                _logger.LogInformation(
                    "📨 Processing payment request, CorrelationId: {CorrelationId}",
                    correlationId);

                // ✅ DEBUG: Log raw message (chỉ trong development)
                _logger.LogDebug("📄 Raw message: {Message}", message);

                // ✅ FIX: Parse với JsonSerializerOptions
                var paymentRequest = JsonSerializer.Deserialize<PaymentRequestedEvent>(
                    message, 
                    JsonOptions);  // ⬅️ THÊM OPTIONS

                if (paymentRequest == null)
                {
                    _logger.LogError(
                        "❌ Failed to deserialize PaymentRequestedEvent. Raw message: {Message}",
                        message);
                    return;
                }

                // ✅ LOG: Verify data được parse
                _logger.LogInformation(
                    "✅ Parsed PaymentRequest: BookingId={BookingId}, " +
                    "Movie={MovieTitle}, Cinema={CinemaName}, " +
                    "ShowDate={ShowDate}, Seats={TotalSeats}, " +
                    "SeatLabels={SeatLabels}",
                    paymentRequest.BookingId,
                    paymentRequest.MovieTitle ?? "(null)",
                    paymentRequest.CinemaName ?? "(null)",
                    paymentRequest.ShowDate,
                    paymentRequest.TotalSeats,
                    string.Join(", ", paymentRequest.SeatLabels ?? new()));

                // Đồng bộ correlationId từ message property
                if (paymentRequest.CorrelationId != correlationId)
                {
                    _logger.LogWarning(
                        "⚠️ CorrelationId mismatch: Message={MessageCorrelationId}, Property={PropertyCorrelationId}. Using property value.",
                        paymentRequest.CorrelationId, correlationId);

                    paymentRequest.CorrelationId = correlationId;
                }

                // ✅ VALIDATE: Check showtime data
                if (string.IsNullOrWhiteSpace(paymentRequest.MovieTitle) ||
                    string.IsNullOrWhiteSpace(paymentRequest.CinemaName) ||
                    paymentRequest.ShowDate == default ||
                    paymentRequest.TotalSeats == 0)
                {
                    _logger.LogWarning(
                        "⚠️ PaymentRequest missing showtime data: " +
                        "MovieTitle={MovieTitle}, CinemaName={CinemaName}, " +
                        "ShowDate={ShowDate}, TotalSeats={TotalSeats}",
                        paymentRequest.MovieTitle,
                        paymentRequest.CinemaName,
                        paymentRequest.ShowDate,
                        paymentRequest.TotalSeats);
                    // Continue anyway - payment will still work, just missing display info
                }

                // Xử lý request thông qua handler
                using var scope = _serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<PaymentRequestHandler>();

                await handler.HandlePaymentRequestAsync(paymentRequest);

                _logger.LogInformation(
                    "✅ Payment request processed successfully, CorrelationId: {CorrelationId}",
                    correlationId);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex,
                    "❌ JSON deserialization error, CorrelationId={CorrelationId}. " +
                    "Raw message: {Message}",
                    correlationId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error processing payment request, CorrelationId={CorrelationId}",
                    correlationId);
            }
        }

        public override void Dispose()
        {
            _consumer?.Dispose();
            base.Dispose();
            _logger.LogInformation("✅ PaymentRequestConsumer disposed");
        }
    }
}