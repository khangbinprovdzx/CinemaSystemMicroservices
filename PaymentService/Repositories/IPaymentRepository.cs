using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PaymentService.Models;

namespace PaymentService.Repositories
{
    /// <summary>
    /// Interface repository cho Payment
    /// </summary>
    public interface IPaymentRepository
    {
        // ===== BASIC CRUD =====
        Task<Payment?> GetByIdAsync(int paymentId);
        Task<Payment?> GetByBookingIdAsync(int bookingId);
        Task<Payment?> GetByTransactionCodeAsync(string transactionCode);
        Task<Payment?> GetByCorrelationIdAsync(string correlationId);
        Task<Payment> CreateAsync(Payment payment);
        Task<bool> UpdateAsync(Payment payment);
        Task<bool> DeleteAsync(int paymentId);

        // ===== QUERIES =====
        Task<List<Payment>> GetByUserIdAsync(string userId);
        Task<List<Payment>> GetByStatusAsync(string status);
        Task<List<Payment>> GetByPaymentMethodAsync(string paymentMethod);
        Task<List<Payment>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate);

        // ===== STATISTICS =====
        Task<decimal> GetTotalAmountByStatusAsync(string status, DateTime fromDate, DateTime toDate);
        Task<int> CountByStatusAsync(string status);

        // ===== CHECK EXISTS =====
        Task<bool> ExistsAsync(int paymentId);
        Task<bool> ExistsByBookingIdAsync(int bookingId);

        // ===== PAGINATION =====
        Task<(List<Payment> Payments, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string? userId = null,
            int? bookingId = null,
            string? status = null,
            string? paymentMethod = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? sortBy = "CreatedAt",
            string? sortOrder = "desc");

        // ===== STATISTICS =====
        Task<Dictionary<string, int>> GetPaymentCountByStatusAsync(DateTime fromDate, DateTime toDate);
        Task<Dictionary<string, decimal>> GetRevenueByPaymentMethodAsync(DateTime fromDate, DateTime toDate);

        // ===== REVENUE REPORT =====
        Task<List<(DateTime Date, decimal Revenue, int Count)>> GetDailyRevenueAsync(DateTime fromDate, DateTime toDate);
        Task<List<(string Month, decimal Revenue, int Count)>> GetMonthlyRevenueAsync(DateTime fromDate, DateTime toDate);

        // ===== SAVE =====
        Task<bool> SaveChangesAsync();
    }
}
