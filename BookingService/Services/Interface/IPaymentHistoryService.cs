using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.Models;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// Payment History service - Lưu lịch sử thanh toán
    /// </summary>
    public interface IPaymentHistoryService
    {
        // ===== CORE OPERATIONS =====

        /// <summary>
        /// Tạo payment history record
        /// </summary>
        Task<PaymentHistory> CreatePaymentHistoryAsync(
            int bookingId,
            string paymentStatus,
            decimal amount,
            string paymentMethod,
            string? transactionId = null,
            string? notes = null);

        /// <summary>
        /// Record refund
        /// </summary>
        Task<PaymentHistory> RecordRefundAsync(
            int bookingId,
            decimal refundAmount,
            string refundReason);

        // ===== QUERIES =====

        /// <summary>
        /// Lấy payment histories theo booking
        /// </summary>
        Task<List<PaymentHistory>> GetByBookingIdAsync(int bookingId);

        /// <summary>
        /// Lấy payment history theo transaction ID
        /// </summary>
        Task<PaymentHistory?> GetByTransactionIdAsync(string transactionId);

        /// <summary>
        /// Lấy payment histories theo status
        /// </summary>
        Task<List<PaymentHistory>> GetByPaymentStatusAsync(string paymentStatus);

        /// <summary>
        /// Lấy payment histories theo date range
        /// </summary>
        Task<List<PaymentHistory>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate);

        // ===== STATISTICS =====

        /// <summary>
        /// Tính tổng revenue theo status và date range
        /// </summary>
        Task<decimal> GetTotalAmountByStatusAsync(
            string paymentStatus,
            DateTime fromDate,
            DateTime toDate);

        /// <summary>
        /// Đếm số lượng payment theo payment method
        /// </summary>
        Task<int> CountByPaymentMethodAsync(
            string paymentMethod,
            DateTime fromDate,
            DateTime toDate);

        // ===== VALIDATION =====

        /// <summary>
        /// Check transaction ID đã tồn tại chưa (tránh duplicate payment)
        /// </summary>
        Task<bool> IsTransactionExistsAsync(string transactionId);

        // ===== REFUND CALCULATION =====

        /// <summary>
        /// Tính refund percentage dựa trên cancellation policy
        /// - Hủy trước 24h: 100%
        /// - Hủy từ 2-24h: 50%
        /// - Hủy dưới 2h: 0%
        /// </summary>
        decimal CalculateRefundPercentage(DateTime showTime, DateTime cancelTime);

        /// <summary>
        /// Tính refund amount dựa trên policy
        /// </summary>
        decimal CalculateRefundAmount(
            decimal originalAmount,
            DateTime showTime,
            DateTime cancelTime);
    }
}