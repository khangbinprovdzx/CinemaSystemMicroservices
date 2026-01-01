using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using BookingService.Models;
using BookingService.Repositories.Interface;
using BookingService.Services.Interface;

namespace BookingService.Services
{
    /// <summary>
    /// Service quản lý lịch sử thanh toán
    /// </summary>
    public class PaymentHistoryService : IPaymentHistoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<PaymentHistoryService> _logger;

        public PaymentHistoryService(
            IUnitOfWork unitOfWork,
            ILogger<PaymentHistoryService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Tạo payment history record
        /// Được gọi khi: Confirm payment, Refund, hoặc bất kỳ thay đổi payment nào
        /// </summary>
        public async Task<PaymentHistory> CreatePaymentHistoryAsync(
            int bookingId,
            string paymentStatus,
            decimal amount,
            string paymentMethod,
            string? transactionId = null,
            string? notes = null)
        {
            try
            {
                // Validate booking exists
                var bookingExists = await _unitOfWork.Bookings.ExistsAsync(bookingId);
                if (!bookingExists)
                {
                    throw new KeyNotFoundException($"Booking {bookingId} không tồn tại");
                }

                // Validate payment status
                var validStatuses = new[] { "Pending", "Processing", "Paid", "Failed", "Refunded" };
                if (!Array.Exists(validStatuses, s => s.Equals(paymentStatus, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new ArgumentException($"Payment status không hợp lệ: {paymentStatus}");
                }

                // Validate amount
                if (amount < 0)
                {
                    throw new ArgumentException("Amount không được âm");
                }

                // Create payment history
                var paymentHistory = new PaymentHistory
                {
                    BookingId = bookingId,
                    PaymentStatus = paymentStatus,
                    Amount = amount,
                    PaymentMethod = paymentMethod,
                    TransactionId = transactionId,
                    Notes = notes,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.PaymentHistories.CreateAsync(paymentHistory);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Tạo payment history: Booking {BookingId}, Status {Status}, Amount {Amount}, Method {Method}",
                    bookingId, paymentStatus, amount, paymentMethod);

                return paymentHistory;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi tạo payment history cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        /// <summary>
        /// Lấy payment histories theo booking
        /// </summary>
        public async Task<List<PaymentHistory>> GetByBookingIdAsync(int bookingId)
        {
            try
            {
                var histories = await _unitOfWork.PaymentHistories.GetByBookingIdAsync(bookingId);

                _logger.LogInformation(
                    "Lấy {Count} payment histories cho Booking {BookingId}",
                    histories.Count, bookingId);

                return histories;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi lấy payment histories cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        /// <summary>
        /// Record refund (hoàn tiền)
        /// Được gọi khi: Cancel booking hoặc Admin refund
        /// </summary>
        public async Task<PaymentHistory> RecordRefundAsync(
            int bookingId,
            decimal refundAmount,
            string refundReason)
        {
            try
            {
                // Validate
                if (refundAmount <= 0)
                {
                    throw new ArgumentException("Refund amount phải lớn hơn 0");
                }

                if (string.IsNullOrWhiteSpace(refundReason))
                {
                    throw new ArgumentException("Refund reason không được rỗng");
                }

                // Get booking to check original payment
                var booking = await _unitOfWork.Bookings.GetByIdAsync(bookingId);
                if (booking == null)
                {
                    throw new KeyNotFoundException($"Booking {bookingId} không tồn tại");
                }

                // Validate refund amount không vượt quá original payment
                if (refundAmount > booking.TotalPrice)
                {
                    throw new ArgumentException(
                        $"Refund amount ({refundAmount}) không được vượt quá total price ({booking.TotalPrice})");
                }

                // Create refund history
                var refundHistory = await CreatePaymentHistoryAsync(
                    bookingId: bookingId,
                    paymentStatus: "Refunded",
                    amount: refundAmount,
                    paymentMethod: booking.PaymentMethod,
                    transactionId: $"REFUND-{DateTime.UtcNow:yyyyMMddHHmmss}",
                    notes: $"Refund: {refundReason}"
                );

                _logger.LogInformation(
                    "✅ Refund: Booking {BookingId}, Amount {Amount}, Reason: {Reason}",
                    bookingId, refundAmount, refundReason);

                return refundHistory;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi record refund cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        /// <summary>
        /// Lấy payment history theo transaction ID
        /// </summary>
        public async Task<PaymentHistory?> GetByTransactionIdAsync(string transactionId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(transactionId))
                {
                    throw new ArgumentException("Transaction ID không được rỗng");
                }

                return await _unitOfWork.PaymentHistories.GetByTransactionIdAsync(transactionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi lấy payment history theo TransactionId {TransactionId}", 
                    transactionId);
                throw;
            }
        }

        /// <summary>
        /// Lấy payment histories theo status
        /// </summary>
        public async Task<List<PaymentHistory>> GetByPaymentStatusAsync(string paymentStatus)
        {
            try
            {
                return await _unitOfWork.PaymentHistories.GetByPaymentStatusAsync(paymentStatus);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi lấy payment histories theo status {Status}", 
                    paymentStatus);
                throw;
            }
        }

        /// <summary>
        /// Lấy payment histories theo date range
        /// </summary>
        public async Task<List<PaymentHistory>> GetByDateRangeAsync(
            DateTime fromDate, 
            DateTime toDate)
        {
            try
            {
                if (fromDate > toDate)
                {
                    throw new ArgumentException("FromDate không được lớn hơn ToDate");
                }

                return await _unitOfWork.PaymentHistories.GetByDateRangeAsync(fromDate, toDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi lấy payment histories từ {FromDate} đến {ToDate}", 
                    fromDate, toDate);
                throw;
            }
        }

        /// <summary>
        /// Tính tổng revenue theo status và date range
        /// </summary>
        public async Task<decimal> GetTotalAmountByStatusAsync(
            string paymentStatus,
            DateTime fromDate,
            DateTime toDate)
        {
            try
            {
                if (fromDate > toDate)
                {
                    throw new ArgumentException("FromDate không được lớn hơn ToDate");
                }

                var total = await _unitOfWork.PaymentHistories.GetTotalAmountByStatusAsync(
                    paymentStatus, fromDate, toDate);

                _logger.LogInformation(
                    "Total {Status} amount từ {FromDate} đến {ToDate}: {Total}",
                    paymentStatus, fromDate.Date, toDate.Date, total);

                return total;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi tính total amount theo status {Status}", 
                    paymentStatus);
                throw;
            }
        }

        /// <summary>
        /// Đếm số lượng payment theo payment method
        /// </summary>
        public async Task<int> CountByPaymentMethodAsync(
            string paymentMethod,
            DateTime fromDate,
            DateTime toDate)
        {
            try
            {
                if (fromDate > toDate)
                {
                    throw new ArgumentException("FromDate không được lớn hơn ToDate");
                }

                return await _unitOfWork.PaymentHistories.CountByPaymentMethodAsync(
                    paymentMethod, fromDate, toDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi đếm payment method {Method}", 
                    paymentMethod);
                throw;
            }
        }

        /// <summary>
        /// Check transaction ID đã tồn tại chưa (tránh duplicate payment)
        /// </summary>
        public async Task<bool> IsTransactionExistsAsync(string transactionId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(transactionId))
                {
                    return false;
                }

                return await _unitOfWork.PaymentHistories.ExistsByTransactionIdAsync(transactionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi check transaction exists {TransactionId}", 
                    transactionId);
                throw;
            }
        }

        /// <summary>
        /// Tính refund percentage dựa trên cancellation policy
        /// - Hủy trước 24h: 100%
        /// - Hủy từ 2-24h: 50%
        /// - Hủy dưới 2h: 0%
        /// </summary>
        public decimal CalculateRefundPercentage(DateTime showTime, DateTime cancelTime)
        {
            var hoursBeforeShow = (showTime - cancelTime).TotalHours;

            if (hoursBeforeShow >= 24)
            {
                return 1.0m; // 100%
            }
            else if (hoursBeforeShow >= 2)
            {
                return 0.5m; // 50%
            }
            else
            {
                return 0m; // 0% - không hoàn tiền
            }
        }

        /// <summary>
        /// Tính refund amount dựa trên policy
        /// </summary>
        public decimal CalculateRefundAmount(
            decimal originalAmount,
            DateTime showTime,
            DateTime cancelTime)
        {
            var percentage = CalculateRefundPercentage(showTime, cancelTime);
            var refundAmount = originalAmount * percentage;

            _logger.LogInformation(
                "Calculate refund: Original {Original}, Percentage {Percentage}%, Refund {Refund}",
                originalAmount, percentage * 100, refundAmount);

            return refundAmount;
        }
    }
}