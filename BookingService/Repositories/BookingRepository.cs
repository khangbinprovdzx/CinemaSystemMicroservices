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
    public class BookingRepository : IBookingRepository
    
    {
        private readonly BookingDbContext _context;
        private readonly ILogger<BookingRepository> _logger;

        public BookingRepository(BookingDbContext context, ILogger<BookingRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===== BASIC CRUD =====

        public async Task<Booking?> GetByIdAsync(int bookingId)
        {
            return await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);
        }

        public async Task<Booking?> GetByIdWithDetailsAsync(int bookingId)
        {
            return await _context.Bookings
                .Include(b => b.BookingDetails)
                .Include(b => b.Tickets)
                .Include(b => b.PaymentHistories)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);
        }

        public async Task<List<Booking>> GetAllAsync()
        {
            return await _context.Bookings
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<Booking> CreateAsync(Booking booking)
        {
            await _context.Bookings.AddAsync(booking);
            return booking;
        }

        public async Task<bool> UpdateAsync(Booking booking)
        {
            booking.UpdatedAt = DateTime.UtcNow;
            _context.Bookings.Update(booking);
            return true;
        }

        public async Task<bool> DeleteAsync(int bookingId)
        {
            var booking = await GetByIdAsync(bookingId);
            if (booking == null) return false;

            _context.Bookings.Remove(booking);
            return true;
        }

        // ===== QUERY WITH FILTERS =====

        public async Task<(List<Booking> bookings, int totalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string? userId = null,
            int? showtimeId = null,
            int? cinemaId = null,
            string? status = null,
            string? paymentStatus = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? sortBy = "BookingDate",
            string? sortOrder = "desc")
        {
            var query = _context.Bookings.AsQueryable();

            // Filters
            if (!string.IsNullOrWhiteSpace(userId))
                query = query.Where(b => b.UserId == userId);

            if (showtimeId.HasValue)
                query = query.Where(b => b.ShowtimeId == showtimeId.Value);

            if (cinemaId.HasValue)
                query = query.Where(b => b.CinemaId == cinemaId.Value);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(b => b.Status == status);

            if (!string.IsNullOrWhiteSpace(paymentStatus))
                query = query.Where(b => b.PaymentStatus == paymentStatus);

            if (fromDate.HasValue)
                query = query.Where(b => b.BookingDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(b => b.BookingDate <= toDate.Value);

            // Total count
            var totalCount = await query.CountAsync();

            // Sorting
            query = sortBy?.ToLower() switch
            {
                "totalprice" => sortOrder?.ToLower() == "asc" 
                    ? query.OrderBy(b => b.TotalPrice) 
                    : query.OrderByDescending(b => b.TotalPrice),
                "showdate" => sortOrder?.ToLower() == "asc" 
                    ? query.OrderBy(b => b.ShowDate) 
                    : query.OrderByDescending(b => b.ShowDate),
                _ => sortOrder?.ToLower() == "asc" 
                    ? query.OrderBy(b => b.BookingDate) 
                    : query.OrderByDescending(b => b.BookingDate)
            };

            // Pagination
            var bookings = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (bookings, totalCount);
        }

        // ===== QUERY BY USER =====

        public async Task<List<Booking>> GetByUserIdAsync(string userId)
        {
            return await _context.Bookings
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetByUserIdWithPaginationAsync(
            string userId,
            int pageNumber,
            int pageSize,
            string? status = null)
        {
            var query = _context.Bookings
                .Where(b => b.UserId == userId);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(b => b.Status == status);

            return await query
                .OrderByDescending(b => b.BookingDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        // ===== QUERY BY SHOWTIME =====

        public async Task<List<Booking>> GetByShowtimeIdAsync(int showtimeId)
        {
            return await _context.Bookings
                .Where(b => b.ShowtimeId == showtimeId)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<int> CountByShowtimeIdAsync(int showtimeId)
        {
            return await _context.Bookings
                .Where(b => b.ShowtimeId == showtimeId)
                .CountAsync();
        }

        // ===== QUERY BY STATUS =====

        public async Task<List<Booking>> GetByStatusAsync(string status)
        {
            return await _context.Bookings
                .Where(b => b.Status == status)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetPendingBookingsAsync()
        {
            return await _context.Bookings
                .Where(b => b.Status == "Pending")
                .OrderBy(b => b.ExpiresAt)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetExpiredBookingsAsync()
        {
            var now = DateTime.UtcNow;
            return await _context.Bookings
                .Where(b => b.Status == "Pending" && b.ExpiresAt < now)
                .ToListAsync();
        }

        // ===== QUERY BY PAYMENT =====

        public async Task<Booking?> GetByPaymentTransactionIdAsync(string transactionId)
        {
            return await _context.Bookings
                .FirstOrDefaultAsync(b => b.PaymentTransactionId == transactionId);
        }

        // ===== STATISTICS =====

        public async Task<int> CountByStatusAsync(string status)
        {
            return await _context.Bookings
                .Where(b => b.Status == status)
                .CountAsync();
        }

        public async Task<int> CountByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Bookings
                .Where(b => b.BookingDate >= fromDate && b.BookingDate <= toDate)
                .CountAsync();
        }

        public async Task<decimal> GetTotalRevenueAsync(
            DateTime fromDate, 
            DateTime toDate, 
            string? paymentStatus = "Paid")
        {
            var query = _context.Bookings
                .Where(b => b.BookingDate >= fromDate && b.BookingDate <= toDate);

            if (!string.IsNullOrWhiteSpace(paymentStatus))
                query = query.Where(b => b.PaymentStatus == paymentStatus);

            return await query.SumAsync(b => b.TotalPrice);
        }

        public async Task<int> GetTotalSeatsBookedAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Bookings
                .Where(b => b.BookingDate >= fromDate && b.BookingDate <= toDate)
                .SumAsync(b => b.TotalSeats);
        }

        // ===== CHECK EXISTS =====

        public async Task<bool> ExistsAsync(int bookingId)
        {
            return await _context.Bookings
                .AnyAsync(b => b.BookingId == bookingId);
        }

        public async Task<bool> HasActiveBookingAsync(string userId, int showtimeId)
        {
            return await _context.Bookings
                .AnyAsync(b => b.UserId == userId &&
                              b.ShowtimeId == showtimeId &&
                              (b.Status == "Pending" || b.Status == "Confirmed"));
        }

        /// <summary>
        /// Lấy danh sách bookings Pending đã hết hạn
        /// </summary>
        public async Task<List<Booking>> GetExpiredPendingBookingsAsync(DateTime currentTime)
        {
            try
            {
                return await _context.Bookings
                    .Include(b => b.BookingDetails)
                    .Where(b =>
                        b.Status == "Pending" &&
                        b.ExpiresAt < currentTime)
                    .OrderBy(b => b.ExpiresAt) // Process oldest first
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting expired pending bookings");
                throw;
            }
        }

        // ===== SAVE CHANGES =====

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }

        /// <summary>
        /// Lấy tất cả bookings Pending của user
        /// Dùng cho SeatsReleasedEvent handler
        /// </summary>
        public async Task<List<Booking>> GetUserPendingBookingsAsync(string userId)
        {
            try
            {
                _logger.LogInformation(
                    "📋 Getting pending bookings for User {UserId}",
                    userId);

                var bookings = await _context.Bookings
                    .Include(b => b.BookingDetails)
                    .Include(b => b.Tickets)
                    .Where(b => 
                        b.UserId == userId && 
                        b.Status == "Pending" &&
                        b.ExpiresAt > DateTime.UtcNow)  // ✅ Chỉ lấy chưa expired
                    .OrderByDescending(b => b.BookingDate)
                    .ToListAsync();

                _logger.LogInformation(
                    "✅ Found {Count} pending bookings for User {UserId}",
                    bookings.Count, userId);

                return bookings;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "❌ Error getting pending bookings for User {UserId}", 
                    userId);
                throw;
            }
        }

    }
}