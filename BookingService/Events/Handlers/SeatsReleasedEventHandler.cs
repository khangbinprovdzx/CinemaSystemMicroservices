using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using BookingService.Events.Messages;
using BookingService.Repositories.Interface;
using BookingService.Services.Interface;

namespace BookingService.Events.Handlers
{
    /// <summary>
    /// Handler xử lý SeatsReleasedEvent từ ShowtimeService
    /// Flow:
    /// 1. Validate event data
    /// 2. Find Booking matching: UserId + ShowtimeId + SeatIds + Status=Pending
    /// 3. Auto-cancel booking (Status → Cancelled)
    /// 4. Create PaymentHistory (log cancel reason)
    /// 5. Invalidate tickets (if any - usually Pending bookings don't have tickets)
    /// </summary>
    public class SeatsReleasedEventHandler
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SeatsReleasedEventHandler> _logger;

        public SeatsReleasedEventHandler(
            IServiceProvider serviceProvider,
            ILogger<SeatsReleasedEventHandler> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý SeatsReleasedEvent
        /// ✅ BUSINESS RULE: Hủy giữ ghế = Hủy booking
        /// </summary>
        public async Task HandleSeatsReleasedAsync(SeatsReleasedEvent evt)
        {
            using var scope = _serviceProvider.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var paymentHistoryService = scope.ServiceProvider.GetRequiredService<IPaymentHistoryService>();
            var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();
            var bookingDetailService = scope.ServiceProvider.GetRequiredService<IBookingDetailService>();

            await unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "🔓 [EVENT] Processing SeatsReleasedEvent: " +
                    "Showtime={ShowtimeId}, User={UserId}, Seats=[{Seats}], CorrelationId={CorrelationId}",
                    evt.ShowtimeId, evt.UserId, string.Join(", ", evt.SeatLabels), evt.CorrelationId);

                // ===== STEP 1: VALIDATION =====
                if (string.IsNullOrWhiteSpace(evt.UserId))
                {
                    _logger.LogWarning("⚠️ Invalid event: UserId is empty");
                    return;
                }

                if (evt.ShowtimeId <= 0)
                {
                    _logger.LogWarning("⚠️ Invalid event: ShowtimeId is invalid");
                    return;
                }

                if (evt.SeatIds == null || !evt.SeatIds.Any())
                {
                    _logger.LogWarning("⚠️ Invalid event: SeatIds is empty");
                    return;
                }

                // ===== STEP 2: FIND MATCHING BOOKING =====
                _logger.LogInformation("🔍 Finding booking matching event criteria...");

                // Get all PENDING bookings for this user
                var userPendingBookings = await unitOfWork.Bookings
                    .GetUserPendingBookingsAsync(evt.UserId); /// Lấy tất cả bookings Pending của user

                if (!userPendingBookings.Any())
                {
                    _logger.LogInformation(
                        "ℹ️ No pending bookings found for User {UserId}. " +
                        "Seats were released but no booking to cancel (user may have already cancelled manually).",
                        evt.UserId);
                    return;
                }

                _logger.LogInformation(
                    "📊 Found {Count} pending bookings for User {UserId}",
                    userPendingBookings.Count, evt.UserId);

                // Find booking matching this specific showtime
                var matchingBooking = userPendingBookings
                    .FirstOrDefault(b => b.ShowtimeId == evt.ShowtimeId);

                if (matchingBooking == null)
                {
                    _logger.LogInformation(
                        "ℹ️ No pending booking found for User {UserId} in Showtime {ShowtimeId}. " +
                        "User may have already cancelled or never created a booking.",
                        evt.UserId, evt.ShowtimeId);
                    return;
                }

                _logger.LogInformation(
                    "✅ Found matching booking: BookingId={BookingId}, TotalSeats={TotalSeats}, TotalPrice={TotalPrice}₫",
                    matchingBooking.BookingId, matchingBooking.TotalSeats, matchingBooking.TotalPrice);

                // ===== STEP 3: VERIFY SEAT MATCH (OPTIONAL - for safety) =====
                var bookingSeatIds = await bookingDetailService
                    .GetSeatIdsByBookingIdAsync(matchingBooking.BookingId);

                // Check if released seats match booking seats
                var releasedSeatIdsSet = evt.SeatIds.ToHashSet();
                var bookingSeatIdsSet = bookingSeatIds.ToHashSet();

                var commonSeats = releasedSeatIdsSet.Intersect(bookingSeatIdsSet).ToList();

                if (!commonSeats.Any())
                {
                    _logger.LogWarning(
                        "⚠️ No common seats between released seats and booking seats. " +
                        "Released: [{Released}], Booking: [{Booking}]. " +
                        "This may be a data inconsistency - will NOT cancel booking.",
                        string.Join(", ", evt.SeatIds), string.Join(", ", bookingSeatIds));
                    return;
                }

                _logger.LogInformation(
                    "✅ Seat match verified: {CommonCount}/{ReleasedCount} released seats match booking",
                    commonSeats.Count, evt.SeatIds.Count);

                // ===== STEP 4: AUTO-CANCEL BOOKING =====
                _logger.LogInformation(
                    "🚫 Auto-cancelling Booking {BookingId} due to seats released by user...",
                    matchingBooking.BookingId);

                var oldStatus = matchingBooking.Status;

                matchingBooking.Status = "Cancelled";
                matchingBooking.CancelledAt = evt.ReleasedAt;
                matchingBooking.CancelReason = 
                    $"Auto-cancelled: User released {evt.ReleasedSeatsCount} seats " +
                    $"(Seats: {string.Join(", ", evt.SeatLabels)})";
                matchingBooking.UpdatedAt = DateTime.UtcNow;
                matchingBooking.Notes = (matchingBooking.Notes ?? "") +
                    $"\n[Auto-Cancelled at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] " +
                    $"User released seats via ShowtimeService. " +
                    $"Released seats: [{string.Join(", ", evt.SeatLabels)}]. " +
                    $"CorrelationId: {evt.CorrelationId}";

                await unitOfWork.Bookings.UpdateAsync(matchingBooking);

                _logger.LogInformation(
                    "✅ Booking {BookingId} status updated: {OldStatus} → {NewStatus}",
                    matchingBooking.BookingId, oldStatus, matchingBooking.Status);

                // ===== STEP 5: CREATE PAYMENT HISTORY (LOG) =====
                await paymentHistoryService.CreatePaymentHistoryAsync(
                    matchingBooking.BookingId,
                    "Cancelled",
                    0, // No refund - booking was Pending
                    matchingBooking.PaymentMethod,
                    null,
                    $"Booking auto-cancelled due to user releasing seats. " +
                    $"Released {evt.ReleasedSeatsCount} seats: [{string.Join(", ", evt.SeatLabels)}]. " +
                    $"CorrelationId: {evt.CorrelationId}. " +
                    $"Event Reason: {evt.Reason}");

                _logger.LogInformation("💳 Payment history created for cancellation");

                // ===== STEP 6: INVALIDATE TICKETS (IF ANY) =====
                // Usually Pending bookings don't have tickets yet, but just in case
                var hasTickets = matchingBooking.Tickets?.Any() ?? false;

                if (hasTickets)
                {
                    _logger.LogInformation(
                        "🎟️ Invalidating {Count} tickets for cancelled booking...",
                        matchingBooking.Tickets!.Count);

                    await ticketService.InvalidateTicketsAsync(matchingBooking.BookingId);

                    _logger.LogInformation("✅ Tickets invalidated");
                }
                else
                {
                    _logger.LogInformation("ℹ️ No tickets to invalidate (Pending booking)");
                }

                // ===== STEP 7: COMMIT TRANSACTION =====
                await unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ [COMPLETED] SeatsReleasedEvent processed successfully: " +
                    "BookingId={BookingId} auto-cancelled, Reason: {Reason}, CorrelationId={CorrelationId}",
                    matchingBooking.BookingId, evt.Reason, evt.CorrelationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Error handling SeatsReleasedEvent: " +
                    "Showtime={ShowtimeId}, User={UserId}, CorrelationId={CorrelationId}",
                    evt.ShowtimeId, evt.UserId, evt.CorrelationId);

                await unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }
    }
}