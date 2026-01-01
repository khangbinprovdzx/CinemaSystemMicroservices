using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Repositories
{
    /// <summary>
    /// Implementation của IPaymentRepository sử dụng Entity Framework Core
    /// </summary>
    public class PaymentRepository : IPaymentRepository
    {
        private readonly PaymentDbContext _context;
        private readonly ILogger<PaymentRepository> _logger;

        public PaymentRepository(
            PaymentDbContext context,
            ILogger<PaymentRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===== BASIC CRUD =====

        public async Task<Payment?> GetByIdAsync(int paymentId)
        {
            return await _context.Payments
                .Include(p => p.Invoice)
                .FirstOrDefaultAsync(p => p.PaymentId == paymentId);
        }

        public async Task<Payment?> GetByBookingIdAsync(int bookingId)
        {
            return await _context.Payments
                .Include(p => p.Invoice)
                .FirstOrDefaultAsync(p => p.BookingId == bookingId);
        }

        public async Task<Payment?> GetByTransactionCodeAsync(string transactionCode)
        {
            return await _context.Payments
                .Include(p => p.Invoice)
                .FirstOrDefaultAsync(p => p.TransactionCode == transactionCode);
        }

        public async Task<Payment?> GetByCorrelationIdAsync(string correlationId)
        {
            return await _context.Payments
                .Include(p => p.Invoice)
                .FirstOrDefaultAsync(p => p.CorrelationId == correlationId);
        }

        public async Task<Payment> CreateAsync(Payment payment)
        {
            await _context.Payments.AddAsync(payment);
            return payment;
        }

        public async Task<bool> UpdateAsync(Payment payment)
        {
            payment.UpdatedAt = DateTime.UtcNow;
            _context.Payments.Update(payment);
            return true;
        }

        public async Task<bool> DeleteAsync(int paymentId)
        {
            var payment = await GetByIdAsync(paymentId);
            if (payment == null) return false;

            _context.Payments.Remove(payment);
            return true;
        }

        // ===== QUERIES =====

        public async Task<List<Payment>> GetByUserIdAsync(string userId)
        {
            return await _context.Payments
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Payment>> GetByStatusAsync(string status)
        {
            return await _context.Payments
                .Where(p => p.PaymentStatus == status)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Payment>> GetByPaymentMethodAsync(string paymentMethod)
        {
            return await _context.Payments
                .Where(p => p.PaymentMethod == paymentMethod)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Payment>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Payments
                .Where(p => p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        // ===== STATISTICS =====

        public async Task<decimal> GetTotalAmountByStatusAsync(
            string status,
            DateTime fromDate,
            DateTime toDate)
        {
            return await _context.Payments
                .Where(p => p.PaymentStatus == status &&
                            p.CreatedAt >= fromDate &&
                            p.CreatedAt <= toDate)
                .SumAsync(p => p.Amount);
        }

        public async Task<int> CountByStatusAsync(string status)
        {
            return await _context.Payments
                .Where(p => p.PaymentStatus == status)
                .CountAsync();
        }

        // ===== CHECK EXISTS =====

        public async Task<bool> ExistsAsync(int paymentId)
        {
            return await _context.Payments.AnyAsync(p => p.PaymentId == paymentId);
        }

        public async Task<bool> ExistsByBookingIdAsync(int bookingId)
        {
            return await _context.Payments.AnyAsync(p => p.BookingId == bookingId);
        }

        // ===== PAGINATION =====
        public async Task<(List<Payment> Payments, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string? userId = null,
            int? bookingId = null,
            string? status = null,
            string? paymentMethod = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? sortBy = "CreatedAt",
            string? sortOrder = "desc")
        {
            var query = _context.Payments.AsQueryable();

            // Filters
            if (!string.IsNullOrWhiteSpace(userId))
                query = query.Where(p => p.UserId == userId);

            if (bookingId.HasValue)
                query = query.Where(p => p.BookingId == bookingId.Value);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(p => p.PaymentStatus == status);

            if (!string.IsNullOrWhiteSpace(paymentMethod))
                query = query.Where(p => p.PaymentMethod == paymentMethod);

            if (fromDate.HasValue)
                query = query.Where(p => p.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(p => p.CreatedAt <= toDate.Value);

            // Total count
            var totalCount = await query.CountAsync();

            // Sorting
            query = (sortBy?.ToLower(), sortOrder?.ToLower()) switch
            {
                ("amount", "asc") => query.OrderBy(p => p.Amount),
                ("amount", "desc") => query.OrderByDescending(p => p.Amount),
                (_, "asc") => query.OrderBy(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            // Pagination
            var payments = await query
                .Include(p => p.Invoice)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (payments, totalCount);
        }

        // ===== STATISTICS =====
        public async Task<Dictionary<string, int>> GetPaymentCountByStatusAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Payments
                .Where(p => p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
                .GroupBy(p => p.PaymentStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);
        }

        public async Task<Dictionary<string, decimal>> GetRevenueByPaymentMethodAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Payments
                .Where(p => p.PaymentStatus == "Success" && p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
                .GroupBy(p => p.PaymentMethod)
                .Select(g => new { Method = g.Key, Revenue = g.Sum(p => p.Amount) })
                .ToDictionaryAsync(x => x.Method, x => x.Revenue);
        }

        // ===== REVENUE REPORT =====
        public async Task<List<(DateTime Date, decimal Revenue, int Count)>> GetDailyRevenueAsync(DateTime fromDate, DateTime toDate)
        {
            var result = await _context.Payments
                .Where(p => p.PaymentStatus == "Success" && p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
                .GroupBy(p => p.CreatedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Revenue = g.Sum(p => p.Amount),
                    Count = g.Count()
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            return result.Select(x => (x.Date, x.Revenue, x.Count)).ToList();
        }

        public async Task<List<(string Month, decimal Revenue, int Count)>> GetMonthlyRevenueAsync(DateTime fromDate, DateTime toDate)
        {
            var result = await _context.Payments
                .Where(p => p.PaymentStatus == "Success" && p.CreatedAt >= fromDate && p.CreatedAt <= toDate)
                .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
                .Select(g => new
                {
                    Month = $"{g.Key.Year}-{g.Key.Month:D2}",
                    Revenue = g.Sum(p => p.Amount),
                    Count = g.Count()
                })
                .OrderBy(x => x.Month)
                .ToListAsync();

            return result.Select(x => (x.Month, x.Revenue, x.Count)).ToList();
        }

        // ===== SAVE =====

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
