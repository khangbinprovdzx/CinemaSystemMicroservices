using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.Models;

namespace BookingService.Repositories.Interface
{
    public interface IPaymentHistoryRepository
    {
        // ===== BASIC CRUD =====
        Task<PaymentHistory?> GetByIdAsync(int paymentHistoryId);
        Task<List<PaymentHistory>> GetByBookingIdAsync(int bookingId);
        Task<PaymentHistory> CreateAsync(PaymentHistory paymentHistory);
        Task<bool> UpdateAsync(PaymentHistory paymentHistory);

        // ===== QUERY BY TRANSACTION =====
        Task<PaymentHistory?> GetByTransactionIdAsync(string transactionId);

        // ===== QUERY BY STATUS =====
        Task<List<PaymentHistory>> GetByPaymentStatusAsync(string paymentStatus);

        // ===== QUERY BY DATE =====
        Task<List<PaymentHistory>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate);

        // ===== STATISTICS =====
        Task<decimal> GetTotalAmountByStatusAsync(string paymentStatus, DateTime fromDate, DateTime toDate);
        Task<int> CountByPaymentMethodAsync(string paymentMethod, DateTime fromDate, DateTime toDate);

        // ===== CHECK EXISTS =====
        Task<bool> ExistsAsync(int paymentHistoryId);
        Task<bool> ExistsByTransactionIdAsync(string transactionId);

        // ===== SAVE CHANGES =====
        Task<bool> SaveChangesAsync();
    }
}