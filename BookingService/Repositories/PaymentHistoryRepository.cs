using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BookingService.Data;
using BookingService.Models;
using BookingService.Repositories.Interface;
using Microsoft.Extensions.Logging;

namespace BookingService.Repositories
{
    public class PaymentHistoryRepository : IPaymentHistoryRepository
    {
        private readonly BookingDbContext _context;
        private readonly ILogger<PaymentHistoryRepository> _logger;

        public PaymentHistoryRepository(BookingDbContext context, ILogger<PaymentHistoryRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<PaymentHistory?> GetByIdAsync(int paymentHistoryId)
        {
            return await _context.PaymentHistories
                .FirstOrDefaultAsync(ph => ph.PaymentHistoryId == paymentHistoryId);
        }

        public async Task<List<PaymentHistory>> GetByBookingIdAsync(int bookingId)
        {
            return await _context.PaymentHistories
                .Where(ph => ph.BookingId == bookingId)
                .OrderByDescending(ph => ph.CreatedAt)
                .ToListAsync();
        }

        public async Task<PaymentHistory> CreateAsync(PaymentHistory paymentHistory)
        {
            await _context.PaymentHistories.AddAsync(paymentHistory);
            return paymentHistory;
        }

        public async Task<bool> UpdateAsync(PaymentHistory paymentHistory)
        {
            _context.PaymentHistories.Update(paymentHistory);
            return true;
        }

        public async Task<PaymentHistory?> GetByTransactionIdAsync(string transactionId)
        {
            return await _context.PaymentHistories
                .FirstOrDefaultAsync(ph => ph.TransactionId == transactionId);
        }

        public async Task<List<PaymentHistory>> GetByPaymentStatusAsync(string paymentStatus)
        {
            return await _context.PaymentHistories
                .Where(ph => ph.PaymentStatus == paymentStatus)
                .OrderByDescending(ph => ph.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<PaymentHistory>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.PaymentHistories
                .Where(ph => ph.CreatedAt >= fromDate && ph.CreatedAt <= toDate)
                .OrderByDescending(ph => ph.CreatedAt)
                .ToListAsync();
        }

        public async Task<decimal> GetTotalAmountByStatusAsync(
            string paymentStatus, 
            DateTime fromDate, 
            DateTime toDate)
        {
            return await _context.PaymentHistories
                .Where(ph => ph.PaymentStatus == paymentStatus &&
                            ph.CreatedAt >= fromDate &&
                            ph.CreatedAt <= toDate)
                .SumAsync(ph => ph.Amount);
        }

        public async Task<int> CountByPaymentMethodAsync(
            string paymentMethod, 
            DateTime fromDate, 
            DateTime toDate)
        {
            return await _context.PaymentHistories
                .Where(ph => ph.PaymentMethod == paymentMethod &&
                            ph.CreatedAt >= fromDate &&
                            ph.CreatedAt <= toDate)
                .CountAsync();
        }

        public async Task<bool> ExistsAsync(int paymentHistoryId)
        {
            return await _context.PaymentHistories
                .AnyAsync(ph => ph.PaymentHistoryId == paymentHistoryId);
        }

        public async Task<bool> ExistsByTransactionIdAsync(string transactionId)
        {
            return await _context.PaymentHistories
                .AnyAsync(ph => ph.TransactionId == transactionId);
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}