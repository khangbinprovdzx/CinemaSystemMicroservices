using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PaymentService.Events.Messages;
using PaymentService.Services;

namespace PaymentService.Events.Handlers
{
    /// <summary>
    /// Handler xử lý PaymentRequestedEvent từ BookingService
    /// </summary>
    public class PaymentRequestHandler
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaymentRequestHandler> _logger;

        public PaymentRequestHandler(
            IServiceProvider serviceProvider,
            ILogger<PaymentRequestHandler> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý PaymentRequestedEvent
        /// Flow:
        /// 1. Validate event data
        /// 2. Call PaymentService to process
        /// 3. PaymentService sẽ publish result (Confirmed/Failed)
        /// </summary>
        public async Task HandlePaymentRequestAsync(PaymentRequestedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();

            try
            {
                _logger.LogInformation(
                    "💳 Handling PaymentRequest: BookingId={BookingId}, Method={Method}, Amount={Amount}, CorrelationId={CorrelationId}",
                    evt.BookingId, evt.PaymentMethod, evt.TotalAmount, evt.CorrelationId);

                // ===== Validate event =====
                if (evt.BookingId <= 0)
                {
                    _logger.LogError("❌ Invalid BookingId: {BookingId}", evt.BookingId);
                    return;
                }

                if (evt.TotalAmount <= 0)
                {
                    _logger.LogError("❌ Invalid Amount: {Amount}", evt.TotalAmount);
                    return;
                }

                if (string.IsNullOrWhiteSpace(evt.PaymentMethod))
                {
                    _logger.LogError("❌ Invalid PaymentMethod");
                    return;
                }

                // ===== Check expiration =====
                if (DateTime.UtcNow > evt.ExpiresAt)
                {
                    _logger.LogWarning(
                        "⚠️ Payment request expired: BookingId={BookingId}, ExpiresAt={ExpiresAt}",
                        evt.BookingId, evt.ExpiresAt);
                    // Optional: You may skip processing here if strictly required
                }

                // ===== Process payment =====
                var payment = await paymentService.ProcessPaymentRequestAsync(evt);

                _logger.LogInformation(
                    "✅ Payment processed: PaymentId={PaymentId}, Status={Status}, CorrelationId={CorrelationId}",
                    payment.PaymentId, payment.PaymentStatus, evt.CorrelationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error handling PaymentRequest: BookingId={BookingId}, CorrelationId={CorrelationId}",
                    evt.BookingId, evt.CorrelationId);

                // TODO: Optionally, publish PaymentFailedEvent here if you want BookingService to be notified
                // Example:
                // await paymentService.FailPaymentAsync(paymentId, "Processing error");

                throw;
            }
        }
    }
}
