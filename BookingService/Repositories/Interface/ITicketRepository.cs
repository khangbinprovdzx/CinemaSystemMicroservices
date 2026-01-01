using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.Models;

namespace BookingService.Repositories.Interface
{
    public interface ITicketRepository
    {
        // ===== BASIC CRUD =====
        Task<Ticket?> GetByIdAsync(int ticketId);
        Task<Ticket?> GetByTicketCodeAsync(string ticketCode);
        Task<List<Ticket>> GetByBookingIdAsync(int bookingId);
        Task<List<Ticket>> GetByIdsAsync(List<int> ticketIds);
        Task<Ticket> CreateAsync(Ticket ticket);
        Task BulkCreateAsync(List<Ticket> tickets);
        Task<bool> UpdateAsync(Ticket ticket);
        Task<bool> BulkUpdateAsync(List<Ticket> tickets);
        Task<bool> DeleteAsync(int ticketId);

        // ===== QUERY BY USER =====
        Task<List<Ticket>> GetByUserEmailAsync(string userEmail);
        Task<List<Ticket>> GetByUserIdAsync(string userId); // Từ Booking.UserId

        // ===== QUERY BY STATUS =====
        Task<List<Ticket>> GetByStatusAsync(string status);
        Task<List<Ticket>> GetActiveTicketsAsync();
        Task<List<Ticket>> GetUsedTicketsAsync();

        // ===== QUERY BY SHOWTIME =====
        Task<List<Ticket>> GetByShowtimeIdAsync(int showtimeId);
        Task<int> CountByShowtimeIdAsync(int showtimeId);

        // ===== QUERY BY DATE =====
        Task<List<Ticket>> GetByShowDateAsync(DateTime showDate);
        Task<List<Ticket>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate);

        // ===== STATISTICS =====
        Task<int> CountByStatusAsync(string status);
        Task<int> CountUsedTicketsAsync(DateTime fromDate, DateTime toDate);

        // ===== CHECK EXISTS =====
        Task<bool> ExistsAsync(int ticketId);
        Task<bool> ExistsByTicketCodeAsync(string ticketCode);

        // ===== SAVE CHANGES =====
        Task<bool> SaveChangesAsync();
    }
}