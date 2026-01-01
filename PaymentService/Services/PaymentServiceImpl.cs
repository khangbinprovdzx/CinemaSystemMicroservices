using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Events.Messages;
using PaymentService.Infrastructure.RabbitMQ;
using PaymentService.Models;
using PaymentService.Repositories;
using PaymentService.DTOs.Request;
using PaymentService.DTOs.Response;
using PaymentService.DTOs.Common;

namespace PaymentService.Services
{
    public class PaymentServiceImpl : IPaymentService
    {
        private readonly IPaymentRepository _paymentRepo;
        private readonly IInvoiceService _invoiceService;
        private readonly IMessagePublisher _messagePublisher;
        private readonly RabbitMQConfiguration _rabbitConfig;
        private readonly ILogger<PaymentServiceImpl> _logger;

        public PaymentServiceImpl(
            IPaymentRepository paymentRepo,
            IInvoiceService invoiceService,
            IMessagePublisher messagePublisher,
            IOptions<RabbitMQConfiguration> rabbitConfig,
            ILogger<PaymentServiceImpl> logger)
        {
            _paymentRepo = paymentRepo;
            _invoiceService = invoiceService;
            _messagePublisher = messagePublisher;
            _rabbitConfig = rabbitConfig.Value;
            _logger = logger;
        }

        /// <summary>
        /// Xử lý payment request từ BookingService
        /// Flow:
        /// 1. Create Payment record (Processing)
        /// 2. Process payment based on method (Cash/VNPay/Momo/ZaloPay)
        /// 3. Publish PaymentConfirmed or PaymentFailed event
        /// </summary>
        public async Task<Payment> ProcessPaymentRequestAsync(PaymentRequestedEvent request)
        {
            try
            {
                _logger.LogInformation(
                    "💳 Processing payment request: BookingId={BookingId}, Method={Method}, Amount={Amount}",
                    request.BookingId, request.PaymentMethod, request.TotalAmount);

                // Step 1: Check if payment already exists
                var existingPayment = await _paymentRepo.GetByBookingIdAsync(request.BookingId);
                if (existingPayment != null)
                {
                    _logger.LogWarning(
                        "⚠️ Payment already exists for BookingId={BookingId}, PaymentId={PaymentId}",
                        request.BookingId, existingPayment.PaymentId);
                    return existingPayment;
                }

                // Step 2: Create Payment record with FULL SHOWTIME INFO ✅
                var payment = new Payment
                {
                    // ===== BOOKING INFO =====
                    BookingId = request.BookingId,
                    UserId = request.UserId,
                    UserEmail = request.UserEmail,
                    UserFullName = request.UserFullName,
                    UserPhoneNumber = request.UserPhoneNumber,

                    // ===== SHOWTIME INFO ✅ =====
                    ShowtimeId = request.ShowtimeId,
                    MovieTitle = request.MovieTitle,
                    CinemaName = request.CinemaName,
                    RoomName = request.RoomName,
                    ShowDate = request.ShowDate,
                    TotalSeats = request.TotalSeats,
                    SeatLabels = string.Join(", ", request.SeatLabels), // Convert List<string> → string

                    // ===== PAYMENT INFO =====
                    Amount = request.TotalAmount,
                    PaymentMethod = request.PaymentMethod,
                    PaymentStatus = "Processing",
                    CorrelationId = request.CorrelationId,

                    // ===== TIMESTAMPS =====
                    CreatedAt = DateTime.UtcNow,
                    ProcessedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _paymentRepo.CreateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Payment record created: PaymentId={PaymentId}, BookingId={BookingId}, Movie={MovieTitle}",
                    payment.PaymentId, request.BookingId, payment.MovieTitle);

                // Step 3: Process payment based on method
                bool paymentSuccess = false;
                string? errorMessage = null;

                switch (request.PaymentMethod.ToUpper())
                {
                    case "CASH":
                        paymentSuccess = await ProcessCashPaymentAsync(payment);
                        break;

                    case "VNPAY":
                        paymentSuccess = await ProcessVNPayAsync(payment);
                        break;

                    case "MOMO":
                        paymentSuccess = await ProcessMomoAsync(payment);
                        break;

                    case "ZALOPAY":
                        paymentSuccess = await ProcessZaloPayAsync(payment);
                        break;

                    default:
                        errorMessage = $"Unsupported payment method: {request.PaymentMethod}";
                        _logger.LogWarning(errorMessage);
                        break;
                }

                // Step 4: Publish result event
                if (paymentSuccess)
                    await PublishPaymentConfirmedAsync(payment, request);
                else
                    await PublishPaymentFailedAsync(payment, request, errorMessage ?? "Payment processing failed");

                return payment;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error processing payment request");
                throw;
            }
        }

        #region ADMIN / STAFF OPERATIONS

        public async Task<PaginatedResultDto<PaymentDto>> GetPaymentsAsync(PaymentFilterDto filter)
        {
            try
            {
                _logger.LogInformation(
                    "📊 Getting payments | Page={Page} | Status={Status} | Method={Method}",
                    filter.PageNumber, filter.PaymentStatus, filter.PaymentMethod);

                var (payments, totalCount) = await _paymentRepo.GetPagedAsync(
                    pageNumber: filter.PageNumber,
                    pageSize: filter.PageSize,
                    userId: filter.UserId,
                    bookingId: filter.BookingId,
                    status: filter.PaymentStatus,
                    paymentMethod: filter.PaymentMethod,
                    fromDate: filter.FromDate,
                    toDate: filter.ToDate,
                    sortBy: filter.SortBy,
                    sortOrder: filter.SortOrder
                );

                var paymentDtos = payments.Select(MapToPaymentDto).ToList();

                return new PaginatedResultDto<PaymentDto>(
                    paymentDtos,
                    totalCount,
                    filter.PageNumber,
                    filter.PageSize
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting payments");
                throw;
            }
        }

        public async Task<bool> ManualConfirmPaymentAsync(
            int paymentId,
            ManualConfirmPaymentDto dto,
            string adminUserId)
        {
            try
            {
                _logger.LogInformation(
                    "🔐 [ADMIN] Manual confirm PaymentId={PaymentId} by AdminId={AdminId}",
                    paymentId, adminUserId);

                var payment = await _paymentRepo.GetByIdAsync(paymentId);
                if (payment == null)
                {
                    _logger.LogWarning("❌ Payment {PaymentId} not found", paymentId);
                    return false;
                }

                if (payment.PaymentStatus == "Success")
                {
                    _logger.LogWarning("⚠️ Payment {PaymentId} already confirmed", paymentId);
                    return false;
                }

                payment.PaymentStatus = "Success";
                payment.PaymentMethod = dto.PaymentMethod;
                payment.TransactionCode ??= $"MANUAL_{payment.PaymentId}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                payment.CompletedAt = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;
                payment.Notes = $"{payment.Notes}\n[Admin {adminUserId} manually confirmed at {DateTime.UtcNow:yyyy-MM-dd HH:mm}] {dto.Notes}";

                await _paymentRepo.UpdateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                var invoice = await _invoiceService.GetInvoiceByPaymentIdAsync(paymentId);
                if (invoice == null)
                {
                    await _invoiceService.CreateInvoiceAsync(payment);
                }

                var confirmedEvent = new Events.Messages.PaymentConfirmedEvent
                {
                    BookingId = payment.BookingId,
                    UserId = payment.UserId,
                    PaymentMethod = payment.PaymentMethod,
                    PaymentTransactionId = payment.TransactionCode ?? string.Empty,
                    PaidAmount = payment.Amount,
                    PaidAt = payment.CompletedAt ?? DateTime.UtcNow,
                    CorrelationId = payment.CorrelationId ?? string.Empty,
                    Notes = $"Manually confirmed by admin {adminUserId}"
                };

                await _messagePublisher.PublishAsync(
                    confirmedEvent,
                    _rabbitConfig.PaymentConfirmedRoutingKey,
                    payment.CorrelationId ?? string.Empty
                );

                _logger.LogInformation(
                    "✅ [ADMIN] Payment {PaymentId} manually confirmed and event published",
                    paymentId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error manually confirming payment");
                return false;
            }
        }

        public async Task<bool> ManualRefundPaymentAsync(
            int paymentId,
            ManualRefundDto dto,
            string adminUserId)
        {
            try
            {
                _logger.LogInformation(
                    "💰 [ADMIN] Manual refund PaymentId={PaymentId} | Amount={Amount} | AdminId={AdminId}",
                    paymentId, dto.RefundAmount, adminUserId);

                var payment = await _paymentRepo.GetByIdAsync(paymentId);
                if (payment == null)
                {
                    _logger.LogWarning("❌ Payment {PaymentId} not found", paymentId);
                    return false;
                }

                if (payment.PaymentStatus != "Success")
                {
                    _logger.LogWarning(
                        "⚠️ Cannot refund PaymentId={PaymentId} with status {Status}",
                        paymentId, payment.PaymentStatus);
                    return false;
                }

                if (dto.RefundAmount > payment.Amount)
                {
                    _logger.LogWarning(
                        "⚠️ Refund amount {RefundAmount} exceeds payment amount {PaymentAmount}",
                        dto.RefundAmount, payment.Amount);
                    return false;
                }

                // Update payment status
                payment.PaymentStatus = "Refunded";
                payment.UpdatedAt = DateTime.UtcNow;
                payment.Notes = $"{payment.Notes}\n[Admin {adminUserId} refunded {dto.RefundAmount} at {DateTime.UtcNow:yyyy-MM-dd HH:mm}] " +
                                $"Reason: {dto.RefundReason}. Method: {dto.RefundMethod ?? "Original method"}";

                await _paymentRepo.UpdateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                _logger.LogWarning("✅ Payment {PaymentId} updated to Refunded status", paymentId);

                // ✅ BUILD RefundEvent
                var refundEvent = new PaymentRefundedEvent
                {
                    BookingId = payment.BookingId,
                    UserId = payment.UserId,
                    PaymentId = paymentId,
                    PaymentMethod = payment.PaymentMethod,
                    PaymentTransactionId = payment.TransactionCode ?? "",
                    RefundAmount = dto.RefundAmount,
                    RefundReason = dto.RefundReason,
                    RefundMethod = dto.RefundMethod ?? payment.PaymentMethod,
                    RefundedBy = adminUserId,
                    RefundedAt = DateTime.UtcNow,
                    CorrelationId = payment.CorrelationId ?? Guid.NewGuid().ToString(),
                    Notes = $"Manual refund by admin {adminUserId}"
                };

                _logger.LogWarning("🔍 DEBUG - Refund Event created: {@RefundEvent}", refundEvent);
                _logger.LogWarning("🔍 DEBUG - Routing key from config: {RoutingKey}", _rabbitConfig.PaymentRefundedRoutingKey);

                // ✅ PUBLISH EVENT
                await _messagePublisher.PublishAsync(
                    refundEvent,
                    _rabbitConfig.PaymentRefundedRoutingKey,  // Should be "payment.refunded"
                    refundEvent.CorrelationId);

                _logger.LogInformation(
                    "✅ [ADMIN] Payment {PaymentId} refunded and event published to BookingService",
                    paymentId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error refunding payment {PaymentId}", paymentId);
                return false;
            }
        }

        #endregion

        #region STATISTICS & REPORTS

        public async Task<PaymentStatisticsDto> GetPaymentStatisticsAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                _logger.LogInformation("📊 Generating payment statistics from {FromDate} to {ToDate}", fromDate, toDate);

                var payments = await _paymentRepo.GetByDateRangeAsync(fromDate, toDate);
                var statusCounts = await _paymentRepo.GetPaymentCountByStatusAsync(fromDate, toDate);
                var methodRevenue = await _paymentRepo.GetRevenueByPaymentMethodAsync(fromDate, toDate);

                var successPayments = payments.Where(p => p.PaymentStatus == "Success").ToList();
                var totalPayments = payments.Count;
                var successCount = successPayments.Count;
                var totalRevenue = successPayments.Sum(p => p.Amount);

                var stats = new PaymentStatisticsDto
                {
                    TotalPayments = totalPayments,
                    TotalRevenue = totalRevenue,
                    AveragePaymentAmount = successCount > 0 ? totalRevenue / successCount : 0,

                    SuccessCount = statusCounts.GetValueOrDefault("Success", 0),
                    PendingCount = statusCounts.GetValueOrDefault("Pending", 0),
                    ProcessingCount = statusCounts.GetValueOrDefault("Processing", 0),
                    FailedCount = statusCounts.GetValueOrDefault("Failed", 0),

                    SuccessRevenue = totalRevenue,
                    SuccessRate = totalPayments > 0
                        ? (decimal)successCount / totalPayments * 100
                        : 0,

                    CashStats = BuildPaymentMethodStats("Cash", successPayments, methodRevenue, totalRevenue),
                    VNPayStats = BuildPaymentMethodStats("VNPay", successPayments, methodRevenue, totalRevenue),
                    MomoStats = BuildPaymentMethodStats("Momo", successPayments, methodRevenue, totalRevenue),
                    ZaloPayStats = BuildPaymentMethodStats("ZaloPay", successPayments, methodRevenue, totalRevenue),

                    FromDate = fromDate,
                    ToDate = toDate,
                    GeneratedAt = DateTime.UtcNow
                };

                _logger.LogInformation("✅ Statistics generated successfully. Total={Total}, Revenue={Revenue}",
                    stats.TotalPayments, stats.TotalRevenue);

                return stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error generating payment statistics");
                throw;
            }
        }

        private static PaymentMethodStats BuildPaymentMethodStats(
            string method,
            List<Payment> successPayments,
            Dictionary<string, decimal> methodRevenue,
            decimal totalRevenue)
        {
            var count = successPayments.Count(p => p.PaymentMethod == method);
            var revenue = methodRevenue.GetValueOrDefault(method, 0);

            return new PaymentMethodStats
            {
                Count = count,
                TotalAmount = revenue,
                Percentage = totalRevenue > 0 ? revenue / totalRevenue * 100 : 0
            };
        }

        public async Task<RevenueReportDto> GetRevenueReportAsync(DateTime fromDate, DateTime toDate, string groupBy = "day")
        {
            try
            {
                _logger.LogInformation("📈 Generating revenue report from {FromDate} to {ToDate}, GroupBy={GroupBy}",
                    fromDate, toDate, groupBy);

                var report = new RevenueReportDto
                {
                    GroupBy = groupBy,
                    FromDate = fromDate,
                    ToDate = toDate
                };

                if (groupBy.Equals("day", StringComparison.OrdinalIgnoreCase))
                {
                    var dailyData = await _paymentRepo.GetDailyRevenueAsync(fromDate, toDate);
                    report.Data = dailyData.Select(d => new RevenueDataPoint
                    {
                        Date = d.Date,
                        Label = d.Date.ToString("yyyy-MM-dd"),
                        Revenue = d.Revenue,
                        PaymentCount = d.Count,
                        AverageAmount = d.Count > 0 ? d.Revenue / d.Count : 0
                    }).ToList();
                }
                else
                {
                    var monthlyData = await _paymentRepo.GetMonthlyRevenueAsync(fromDate, toDate);
                    report.Data = monthlyData.Select(m => new RevenueDataPoint
                    {
                        Date = DateTime.Parse($"{m.Month}-01"),
                        Label = m.Month,
                        Revenue = m.Revenue,
                        PaymentCount = m.Count,
                        AverageAmount = m.Count > 0 ? m.Revenue / m.Count : 0
                    }).ToList();
                }

                report.TotalRevenue = report.Data.Sum(d => d.Revenue);
                report.TotalPayments = report.Data.Sum(d => d.PaymentCount);

                _logger.LogInformation("✅ Revenue report generated: {Points} data points, TotalRevenue={Revenue}",
                    report.Data.Count, report.TotalRevenue);

                return report;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error generating revenue report");
                throw;
            }
        }

        #endregion

        #region MAPPING HELPERS

        private static PaymentDto MapToPaymentDto(Payment payment)
        {
            if (payment == null) return null!;

            return new PaymentDto
            {
                PaymentId = payment.PaymentId,
                BookingId = payment.BookingId,
                UserId = payment.UserId,
                UserEmail = payment.UserEmail,
                UserFullName = payment.UserFullName,

                ShowtimeId = payment.ShowtimeId,
                MovieTitle = payment.MovieTitle ?? string.Empty,
                CinemaName = payment.CinemaName ?? string.Empty,
                RoomName = payment.RoomName ?? string.Empty,
                ShowDate = payment.ShowDate,
                TotalSeats = payment.TotalSeats,
                SeatLabels = payment.SeatLabels ?? string.Empty,

                Amount = payment.Amount,
                PaymentMethod = payment.PaymentMethod,
                PaymentStatus = payment.PaymentStatus,
                TransactionCode = payment.TransactionCode,
                PaymentUrl = payment.PaymentUrl,
                ErrorMessage = payment.ErrorMessage,
                CorrelationId = payment.CorrelationId,

                CreatedAt = payment.CreatedAt,
                ProcessedAt = payment.ProcessedAt,
                CompletedAt = payment.CompletedAt,

                InvoiceNumber = payment.Invoice?.InvoiceNumber
            };
        }

        #endregion

        #region Payment Method Handlers

        private async Task<bool> ProcessCashPaymentAsync(Payment payment)
        {
            try
            {
                _logger.LogInformation("💵 Processing CASH payment: PaymentId={PaymentId}", payment.PaymentId);
                await Task.Delay(1000);

                payment.PaymentStatus = "Success";
                payment.TransactionCode = $"CASH_{payment.PaymentId}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                payment.CompletedAt = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;

                await _paymentRepo.UpdateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                await _invoiceService.CreateInvoiceAsync(payment);

                _logger.LogInformation(
                    "✅ CASH payment confirmed: PaymentId={PaymentId}, TransactionCode={TransactionCode}",
                    payment.PaymentId, payment.TransactionCode);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error processing CASH payment");
                return false;
            }
        }

        private async Task<bool> ProcessVNPayAsync(Payment payment)
        {
            try
            {
                _logger.LogInformation("🏦 Processing VNPAY payment: PaymentId={PaymentId}", payment.PaymentId);
                await Task.Delay(2000);

                payment.PaymentStatus = "Success";
                payment.TransactionCode = $"VNPAY_{payment.PaymentId}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                payment.PaymentUrl = $"https://vnpay.vn/payment/{payment.TransactionCode}";
                payment.CompletedAt = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;

                await _paymentRepo.UpdateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                await _invoiceService.CreateInvoiceAsync(payment);

                _logger.LogInformation("✅ VNPAY payment confirmed: PaymentId={PaymentId}", payment.PaymentId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error processing VNPAY payment");
                return false;
            }
        }

        private async Task<bool> ProcessMomoAsync(Payment payment)
        {
            try
            {
                _logger.LogInformation("📱 Processing MOMO payment: PaymentId={PaymentId}", payment.PaymentId);
                await Task.Delay(2000);

                payment.PaymentStatus = "Success";
                payment.TransactionCode = $"MOMO_{payment.PaymentId}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                payment.PaymentUrl = $"https://momo.vn/payment/{payment.TransactionCode}";
                payment.CompletedAt = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;

                await _paymentRepo.UpdateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                await _invoiceService.CreateInvoiceAsync(payment);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error processing MOMO payment");
                return false;
            }
        }

        private async Task<bool> ProcessZaloPayAsync(Payment payment)
        {
            try
            {
                _logger.LogInformation("💙 Processing ZALOPAY payment: PaymentId={PaymentId}", payment.PaymentId);
                await Task.Delay(2000);

                payment.PaymentStatus = "Success";
                payment.TransactionCode = $"ZALO_{payment.PaymentId}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                payment.PaymentUrl = $"https://zalopay.vn/payment/{payment.TransactionCode}";
                payment.CompletedAt = DateTime.UtcNow;
                payment.UpdatedAt = DateTime.UtcNow;

                await _paymentRepo.UpdateAsync(payment);
                await _paymentRepo.SaveChangesAsync();

                await _invoiceService.CreateInvoiceAsync(payment);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error processing ZALOPAY payment");
                return false;
            }
        }

        #endregion

        #region Publish Events

        private async Task PublishPaymentConfirmedAsync(Payment payment, PaymentRequestedEvent request)
        {
            var confirmedEvent = new PaymentConfirmedEvent
            {
                BookingId = payment.BookingId,
                UserId = payment.UserId,
                PaymentMethod = payment.PaymentMethod,
                PaymentTransactionId = payment.TransactionCode ?? "",
                PaidAmount = payment.Amount,
                PaymentGatewayResponse = payment.GatewayResponse,
                PaidAt = payment.CompletedAt ?? DateTime.UtcNow,
                CorrelationId = payment.CorrelationId ?? "",
                Notes = "Payment confirmed successfully"
            };

            await _messagePublisher.PublishAsync(
                confirmedEvent,
                _rabbitConfig.PaymentConfirmedRoutingKey,
                payment.CorrelationId ?? "");

            _logger.LogInformation(
                "📤 Published PaymentConfirmedEvent: BookingId={BookingId}, CorrelationId={CorrelationId}",
                payment.BookingId, payment.CorrelationId);
        }

        private async Task PublishPaymentFailedAsync(Payment payment, PaymentRequestedEvent request, string reason)
        {
            payment.PaymentStatus = "Failed";
            payment.ErrorMessage = reason;
            payment.CompletedAt = DateTime.UtcNow;
            payment.UpdatedAt = DateTime.UtcNow;

            await _paymentRepo.UpdateAsync(payment);
            await _paymentRepo.SaveChangesAsync();

            var failedEvent = new PaymentFailedEvent
            {
                BookingId = payment.BookingId,
                UserId = payment.UserId,
                PaymentMethod = payment.PaymentMethod,
                PaymentTransactionId = payment.TransactionCode,
                FailureReason = reason,
                ErrorCode = payment.ErrorCode,
                ErrorDetails = payment.ErrorMessage,
                FailedAt = DateTime.UtcNow,
                CorrelationId = payment.CorrelationId ?? "",
                IsRetryable = true
            };

            await _messagePublisher.PublishAsync(
                failedEvent,
                _rabbitConfig.PaymentFailedRoutingKey,
                payment.CorrelationId ?? "");

            _logger.LogWarning(
                "📤 Published PaymentFailedEvent: BookingId={BookingId}, Reason={Reason}",
                payment.BookingId, reason);
        }

        #endregion

        public async Task<bool> ConfirmPaymentAsync(int paymentId)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> FailPaymentAsync(int paymentId, string reason, string? errorCode = null)
        {
            throw new NotImplementedException();
        }

        public async Task<Payment?> GetPaymentByIdAsync(int paymentId)
        {
            return await _paymentRepo.GetByIdAsync(paymentId);
        }

        public async Task<Payment?> GetPaymentByBookingIdAsync(int bookingId)
        {
            return await _paymentRepo.GetByBookingIdAsync(bookingId);
        }
    }
}