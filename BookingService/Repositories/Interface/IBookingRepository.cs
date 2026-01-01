using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.Models;

namespace BookingService.Repositories.Interface
{
    public interface IBookingRepository
    {
        // ===== BASIC CRUD =====
        Task<Booking?> GetByIdAsync(int bookingId);
        Task<Booking?> GetByIdWithDetailsAsync(int bookingId); // Include BookingDetails + Tickets
        Task<List<Booking>> GetAllAsync();
        Task<Booking> CreateAsync(Booking booking);
        Task<bool> UpdateAsync(Booking booking);
        Task<bool> DeleteAsync(int bookingId);

        // ===== QUERY WITH FILTERS =====
        Task<(List<Booking> bookings, int totalCount)> GetPagedAsync(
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
            string? sortOrder = "desc");

        // ===== QUERY BY USER =====
        Task<List<Booking>> GetByUserIdAsync(string userId);
        Task<List<Booking>> GetByUserIdWithPaginationAsync(
            string userId,
            int pageNumber,
            int pageSize,
            string? status = null);

        // ===== QUERY BY SHOWTIME =====
        Task<List<Booking>> GetByShowtimeIdAsync(int showtimeId);
        Task<int> CountByShowtimeIdAsync(int showtimeId);

        // ===== QUERY BY STATUS =====
        Task<List<Booking>> GetByStatusAsync(string status);
        Task<List<Booking>> GetPendingBookingsAsync();
        Task<List<Booking>> GetExpiredBookingsAsync(); // ExpiresAt < now & Status = Pending

        // ===== QUERY BY PAYMENT =====
        Task<Booking?> GetByPaymentTransactionIdAsync(string transactionId);

        // ===== STATISTICS =====
        Task<int> CountByStatusAsync(string status);
        Task<int> CountByDateRangeAsync(DateTime fromDate, DateTime toDate);
        Task<decimal> GetTotalRevenueAsync(DateTime fromDate, DateTime toDate, string? paymentStatus = "Paid");
        Task<int> GetTotalSeatsBookedAsync(DateTime fromDate, DateTime toDate);

        // ===== CHECK EXISTS =====
        Task<bool> ExistsAsync(int bookingId);
        Task<bool> HasActiveBookingAsync(string userId, int showtimeId);

        /// <summary>
        /// Lấy danh sách bookings Pending đã hết hạn (for background job)
        /// </summary>
        Task<List<Booking>> GetExpiredPendingBookingsAsync(DateTime currentTime);

        // ===== SAVE CHANGES =====
        Task<bool> SaveChangesAsync();

        /// <summary>
        /// Lấy tất cả bookings Pending của user (for SeatsReleasedEvent handler)
        /// </summary>
        Task<List<Booking>> GetUserPendingBookingsAsync(string userId);
    }
}