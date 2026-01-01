using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using BookingService.Events.Messages;
using BookingService.Repositories.Interface;
using BookingService.Services.Interface;
using BookingService.DTOs.External;
namespace BookingService.Events.Handlers
{
    /// <summary>
    /// Handler xử lý Payment events từ PaymentService
    /// </summary>
    public class PaymentEventHandler
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PaymentEventHandler> _logger;
        public PaymentEventHandler(
            IServiceProvider serviceProvider,
            ILogger<PaymentEventHandler> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý PaymentConfirmedEvent
        /// Flow:
        /// 1. Validate booking exists & Pending
        /// 2. Confirm seats with ShowtimeService
        /// 3. Update Booking (Confirmed, Paid)
        /// 4. Create PaymentHistory
        /// 5. Generate Tickets
        /// </summary>
        public async Task HandlePaymentConfirmedAsync(PaymentConfirmedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var showtimeClient = scope.ServiceProvider.GetRequiredService<IShowtimeApiClient>();
            var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();
            var paymentHistoryService = scope.ServiceProvider.GetRequiredService<IPaymentHistoryService>();
            var bookingDetailService = scope.ServiceProvider.GetRequiredService<IBookingDetailService>();

            await unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "💳 Processing PaymentConfirmed: BookingId={BookingId}, CorrelationId={CorrelationId}",
                    evt.BookingId, evt.CorrelationId);

                // Step 1: Validate booking
                var booking = await unitOfWork.Bookings.GetByIdWithDetailsAsync(evt.BookingId);

                if (booking == null)
                {
                    _logger.LogError(
                        "❌ Booking {BookingId} not found for PaymentConfirmed",
                        evt.BookingId);
                    return;
                }

                // Check status
                if (booking.Status != "Pending")
                {
                    _logger.LogWarning(
                        "⚠️ Booking {BookingId} is not Pending (Status={Status}), skipping confirm",
                        evt.BookingId, booking.Status);
                    return;
                }

                // ✅ FIX: Check if expired (seats may have expired)
                if (DateTime.UtcNow > booking.ExpiresAt)
                {
                    _logger.LogWarning(
                        "⚠️ Booking {BookingId} has expired (ExpiresAt={ExpiresAt}). " +
                        "Payment confirmed but seats expired. Will NOT confirm booking.",
                        evt.BookingId, booking.ExpiresAt);

                    // ❌ DO NOT confirm - seats are gone
                    // Just update payment info but keep Status = Pending/Expired
                    booking.Status = "Expired";
                    booking.PaymentStatus = "Paid"; // Payment succeeded
                    booking.PaymentMethod = evt.PaymentMethod;
                    booking.PaymentTransactionId = evt.PaymentTransactionId;
                    booking.UpdatedAt = DateTime.UtcNow;
                    booking.Notes = (booking.Notes ?? "") +
                        $"\n[Payment confirmed at {evt.PaidAt:yyyy-MM-dd HH:mm:ss} but booking expired at {booking.ExpiresAt:yyyy-MM-dd HH:mm:ss}] " +
                        $"CorrelationId: {evt.CorrelationId}. REFUND REQUIRED!";

                    await unitOfWork.Bookings.UpdateAsync(booking);

                    // Create payment history
                    await paymentHistoryService.CreatePaymentHistoryAsync(
                        evt.BookingId,
                        "Paid",
                        evt.PaidAmount,
                        evt.PaymentMethod,
                        evt.PaymentTransactionId,
                        $"Payment confirmed but booking expired. CorrelationId: {evt.CorrelationId}. " +
                        $"Gateway Response: {evt.PaymentGatewayResponse}. REFUND REQUIRED!");

                    await unitOfWork.CommitTransactionAsync();

                    _logger.LogError(
                        "❌ Booking {BookingId} expired before payment. Marked as Expired. MANUAL REFUND REQUIRED!",
                        evt.BookingId);

                    // TODO: Auto-trigger refund to PaymentService
                    return;
                }

                // Step 2: Confirm seats with ShowtimeService
                var seatIds = await bookingDetailService.GetSeatIdsByBookingIdAsync(evt.BookingId);

                var confirmRequest = new ConfirmBookingRequestDto
                {
                    BookingId = evt.BookingId,
                    SeatIds = seatIds,
                    UserId = evt.UserId
                };

                var confirmSuccess = await showtimeClient.ConfirmBookingAsync(
                    booking.ShowtimeId,
                    confirmRequest);

                if (!confirmSuccess)
                {
                    _logger.LogError(
                        "❌ Failed to confirm seats with ShowtimeService for Booking {BookingId}. " +
                        "Seats may have expired or been taken.",
                        evt.BookingId);

                    // ✅ FIX: Mark as Expired instead of rollback
                    booking.Status = "Expired";
                    booking.PaymentStatus = "Paid";
                    booking.PaymentMethod = evt.PaymentMethod;
                    booking.PaymentTransactionId = evt.PaymentTransactionId;
                    booking.UpdatedAt = DateTime.UtcNow;
                    booking.Notes = (booking.Notes ?? "") +
                        $"\n[Payment confirmed at {evt.PaidAt:yyyy-MM-dd HH:mm:ss} but seat confirmation failed] " +
                        $"CorrelationId: {evt.CorrelationId}. Seats may be expired. REFUND REQUIRED!";

                    await unitOfWork.Bookings.UpdateAsync(booking);

                    // Create payment history
                    await paymentHistoryService.CreatePaymentHistoryAsync(
                        evt.BookingId,
                        "Paid",
                        evt.PaidAmount,
                        evt.PaymentMethod,
                        evt.PaymentTransactionId,
                        $"Payment confirmed but seat confirmation failed. CorrelationId: {evt.CorrelationId}. " +
                        $"REFUND REQUIRED!");

                    await unitOfWork.CommitTransactionAsync();

                    // TODO: Auto-trigger refund to PaymentService
                    return;
                }

                // Step 3: Update Booking (SUCCESS PATH)
                booking.Status = "Confirmed";
                booking.PaymentStatus = "Paid";
                booking.PaymentMethod = evt.PaymentMethod;
                booking.PaymentTransactionId = evt.PaymentTransactionId;
                booking.ConfirmedAt = evt.PaidAt;
                booking.UpdatedAt = DateTime.UtcNow;

                await unitOfWork.Bookings.UpdateAsync(booking);

                // Step 4: Create Payment History
                await paymentHistoryService.CreatePaymentHistoryAsync(
                    evt.BookingId,
                    "Paid",
                    evt.PaidAmount,
                    evt.PaymentMethod,
                    evt.PaymentTransactionId,
                    $"Payment confirmed via RabbitMQ. CorrelationId: {evt.CorrelationId}. " +
                    $"Gateway Response: {evt.PaymentGatewayResponse}");

                // Step 5: Generate Tickets
                var tickets = await ticketService.GenerateTicketsAsync(booking);

                await unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ Payment confirmed successfully: BookingId={BookingId}, " +
                    "Tickets={TicketCount}, CorrelationId={CorrelationId}",
                    evt.BookingId, tickets.Count, evt.CorrelationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error handling PaymentConfirmed for BookingId={BookingId}",
                    evt.BookingId);

                await unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// Xử lý PaymentFailedEvent
        /// Flow:
        /// 1. Validate booking exists
        /// 2. Update Booking notes with failure reason
        /// 3. Create PaymentHistory (Failed)
        /// 4. Keep booking in Pending state (user can retry)
        /// </summary>
        public async Task HandlePaymentFailedAsync(PaymentFailedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var paymentHistoryService = scope.ServiceProvider.GetRequiredService<IPaymentHistoryService>();

            try
            {
                _logger.LogWarning(
                    "⚠️ Processing PaymentFailed: BookingId={BookingId}, Reason={Reason}, CorrelationId={CorrelationId}",
                    evt.BookingId, evt.FailureReason, evt.CorrelationId);

                // Step 1: Validate booking
                var booking = await unitOfWork.Bookings.GetByIdAsync(evt.BookingId);

                if (booking == null)
                {
                    _logger.LogError(
                        "❌ Booking {BookingId} not found for PaymentFailed",
                        evt.BookingId);
                    return;
                }

                // Step 2: Update booking notes
                booking.Notes = (booking.Notes ?? "") +
                    $"\n[Payment Failed at {evt.FailedAt:yyyy-MM-dd HH:mm:ss}] " +
                    $"Method: {evt.PaymentMethod}, Reason: {evt.FailureReason}, " +
                    $"ErrorCode: {evt.ErrorCode}, CorrelationId: {evt.CorrelationId}";

                booking.UpdatedAt = DateTime.UtcNow;
                await unitOfWork.Bookings.UpdateAsync(booking);

                // Step 3: Create Payment History (Failed)
                await paymentHistoryService.CreatePaymentHistoryAsync(
                    evt.BookingId,
                    "Failed",
                    0, // No amount charged
                    evt.PaymentMethod,
                    evt.PaymentTransactionId,
                    $"Payment failed: {evt.FailureReason}. ErrorCode: {evt.ErrorCode}. " +
                    $"CorrelationId: {evt.CorrelationId}. Details: {evt.ErrorDetails}");

                await unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Payment failure recorded: BookingId={BookingId}, " +
                    "IsRetryable={IsRetryable}, CorrelationId={CorrelationId}",
                    evt.BookingId, evt.IsRetryable, evt.CorrelationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error handling PaymentFailed for BookingId={BookingId}",
                    evt.BookingId);
                throw;
            }
        }

        /// <summary>
        /// Xử lý PaymentRefundedEvent
        /// Flow:
        /// 1. Validate booking exists
        /// 2. Release seats in ShowtimeService (về Available)
        /// 3. Update Booking → Cancelled
        /// 4. Update PaymentStatus → Refunded
        /// 5. Invalidate Tickets → Cancelled
        /// 6. Create PaymentHistory (Refunded)
        /// </summary>
        public async Task HandlePaymentRefundedAsync(PaymentRefundedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var paymentHistoryService = scope.ServiceProvider.GetRequiredService<IPaymentHistoryService>();
            var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();
            var showtimeClient = scope.ServiceProvider.GetRequiredService<IShowtimeApiClient>();
            var bookingDetailService = scope.ServiceProvider.GetRequiredService<IBookingDetailService>();

            await unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "💰 [START] Processing PaymentRefunded: BookingId={BookingId}, Amount={Amount}, RefundedBy={RefundedBy}, CorrelationId={CorrelationId}",
                    evt.BookingId, evt.RefundAmount, evt.RefundedBy, evt.CorrelationId);

                // Step 1: Validate booking exists
                var booking = await unitOfWork.Bookings.GetByIdWithDetailsAsync(evt.BookingId);
                
                if (booking == null)
                {
                    _logger.LogError("❌ Booking {BookingId} not found", evt.BookingId);
                    return;
                }

                _logger.LogInformation(
                    "📋 Current booking state: Status={Status}, PaymentStatus={PaymentStatus}",
                    booking.Status, booking.PaymentStatus);

                // Check if already refunded
                if (booking.PaymentStatus == "Refunded")
                {
                    _logger.LogWarning("⚠️ Booking {BookingId} already refunded, skipping", evt.BookingId);
                    return;
                }

                // Step 2: Release seats in ShowtimeService (quan trọng!)
                _logger.LogInformation("🎫 Releasing seats in ShowtimeService...");
                
                var seatIds = await bookingDetailService.GetSeatIdsByBookingIdAsync(evt.BookingId);
                
                if (seatIds.Any())
                {
                    var cancelRequest = new CancelBookingRequestDto
                    {
                        BookingId = evt.BookingId,
                        SeatIds = seatIds
                    };

                    bool seatsReleased = await showtimeClient.CancelBookingAsync(
                        booking.ShowtimeId,
                        cancelRequest);

                    if (seatsReleased)
                    {
                        _logger.LogInformation(
                            "✅ Released {Count} seats in ShowtimeService (now Available)",
                            seatIds.Count);
                    }
                    else
                    {
                        _logger.LogWarning(
                            "⚠️ Failed to release seats in ShowtimeService, but continuing...");
                    }
                }
                else
                {
                    _logger.LogWarning("⚠️ No seat IDs found for Booking {BookingId}", evt.BookingId);
                }

                // Step 3: Update booking status
                var oldStatus = booking.Status;
                var oldPaymentStatus = booking.PaymentStatus;

                booking.PaymentStatus = "Refunded";
                
                // Chỉ update Status → Cancelled nếu đang Confirmed
                if (booking.Status == "Confirmed")
                {
                    booking.Status = "Cancelled";
                    booking.CancelledAt = evt.RefundedAt;
                    booking.CancelReason = $"Admin refund by {evt.RefundedBy}: {evt.RefundReason}";
                    
                    _logger.LogInformation(
                        "🔄 Status changed: {OldStatus} → {NewStatus}",
                        oldStatus, booking.Status);
                }
                
                booking.UpdatedAt = DateTime.UtcNow;
                booking.Notes = (booking.Notes ?? "") +
                    $"\n[Payment Refunded at {evt.RefundedAt:yyyy-MM-dd HH:mm:ss}] " +
                    $"Amount: {evt.RefundAmount:N0}₫, Reason: {evt.RefundReason}, " +
                    $"RefundedBy: {evt.RefundedBy}, Method: {evt.RefundMethod}";

                await unitOfWork.Bookings.UpdateAsync(booking);
                
                _logger.LogInformation(
                    "✅ Booking updated: Status={Status}, PaymentStatus={PaymentStatus}",
                    booking.Status, booking.PaymentStatus);

                // Step 4: Create payment history
                await paymentHistoryService.CreatePaymentHistoryAsync(
                    evt.BookingId,
                    "Refunded",
                    evt.RefundAmount,
                    evt.RefundMethod,
                    evt.PaymentTransactionId,
                    $"Admin refund by {evt.RefundedBy}: {evt.RefundReason}. CorrelationId: {evt.CorrelationId}");

                _logger.LogInformation("💳 Payment history created for refund");

                // Step 5: Invalidate tickets (set Status = Cancelled)
                var ticketsCount = booking.Tickets?.Count ?? 0;
                
                if (ticketsCount > 0)
                {
                    _logger.LogInformation("🎟️ Invalidating {Count} tickets...", ticketsCount);
                    
                    await ticketService.InvalidateTicketsAsync(evt.BookingId);
                    
                    _logger.LogInformation("✅ All tickets set to Cancelled status");
                }
                else
                {
                    _logger.LogWarning("⚠️ No tickets found for Booking {BookingId}", evt.BookingId);
                }

                // Step 6: Commit transaction
                await unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ [COMPLETED] Payment refunded successfully: BookingId={BookingId}, Amount={Amount:N0}₫, Seats released, Tickets cancelled",
                    evt.BookingId, evt.RefundAmount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "❌ Error handling PaymentRefunded for BookingId={BookingId}", 
                    evt.BookingId);
                
                await unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

    }
}