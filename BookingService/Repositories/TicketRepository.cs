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
    public class TicketRepository : ITicketRepository
    {
        private readonly BookingDbContext _context;
        private readonly ILogger<TicketRepository> _logger;

        public TicketRepository(BookingDbContext context, ILogger<TicketRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<Ticket?> GetByIdAsync(int ticketId)
        {
            return await _context.Tickets
                .FirstOrDefaultAsync(t => t.TicketId == ticketId);
        }

        public async Task<Ticket?> GetByTicketCodeAsync(string ticketCode)
        {
            return await _context.Tickets
                .FirstOrDefaultAsync(t => t.TicketCode == ticketCode);
        }

        public async Task<List<Ticket>> GetByBookingIdAsync(int bookingId)
        {
            return await _context.Tickets
                .Where(t => t.BookingId == bookingId)
                .OrderBy(t => t.SeatLabel)
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetByIdsAsync(List<int> ticketIds)
        {
            return await _context.Tickets
                .Where(t => ticketIds.Contains(t.TicketId))
                .ToListAsync();
        }

        public async Task<Ticket> CreateAsync(Ticket ticket)
        {
            await _context.Tickets.AddAsync(ticket);
            return ticket;
        }

        public async Task BulkCreateAsync(List<Ticket> tickets)
        {
            await _context.Tickets.AddRangeAsync(tickets);
        }

        public async Task<bool> UpdateAsync(Ticket ticket)
        {
            ticket.UpdatedAt = DateTime.UtcNow;
            _context.Tickets.Update(ticket);
            return true;
        }

        public async Task<bool> BulkUpdateAsync(List<Ticket> tickets)
        {
            foreach (var ticket in tickets)
            {
                ticket.UpdatedAt = DateTime.UtcNow;
            }
            _context.Tickets.UpdateRange(tickets);
            return true;
        }

        public async Task<bool> DeleteAsync(int ticketId)
        {
            var ticket = await GetByIdAsync(ticketId);
            if (ticket == null) return false;

            _context.Tickets.Remove(ticket);
            return true;
        }

        public async Task<List<Ticket>> GetByUserEmailAsync(string userEmail)
        {
            return await _context.Tickets
                .Where(t => t.UserEmail == userEmail)
                .OrderByDescending(t => t.IssuedAt)
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetByUserIdAsync(string userId)
        {
            return await _context.Tickets
                .Include(t => t.Booking)
                .Where(t => t.Booking.UserId == userId)
                .OrderByDescending(t => t.IssuedAt)
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetByStatusAsync(string status)
        {
            return await _context.Tickets
                .Where(t => t.Status == status)
                .OrderByDescending(t => t.IssuedAt)
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetActiveTicketsAsync()
        {
            return await GetByStatusAsync("Active");
        }

        public async Task<List<Ticket>> GetUsedTicketsAsync()
        {
            return await GetByStatusAsync("Used");
        }

        public async Task<List<Ticket>> GetByShowtimeIdAsync(int showtimeId)
        {
            return await _context.Tickets
                .Where(t => t.ShowtimeId == showtimeId)
                .OrderBy(t => t.SeatLabel)
                .ToListAsync();
        }

        public async Task<int> CountByShowtimeIdAsync(int showtimeId)
        {
            return await _context.Tickets
                .Where(t => t.ShowtimeId == showtimeId)
                .CountAsync();
        }

        public async Task<List<Ticket>> GetByShowDateAsync(DateTime showDate)
        {
            var date = showDate.Date;
            return await _context.Tickets
                .Where(t => t.ShowDate.Date == date)
                .OrderBy(t => t.ShowTime)
                .ToListAsync();
        }

        public async Task<List<Ticket>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Tickets
                .Where(t => t.ShowDate >= fromDate && t.ShowDate <= toDate)
                .OrderBy(t => t.ShowDate)
                .ToListAsync();
        }

        public async Task<int> CountByStatusAsync(string status)
        {
            return await _context.Tickets
                .Where(t => t.Status == status)
                .CountAsync();
        }

        public async Task<int> CountUsedTicketsAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Tickets
                .Where(t => t.UsedAt.HasValue && 
                           t.UsedAt.Value >= fromDate && 
                           t.UsedAt.Value <= toDate)
                .CountAsync();
        }

        public async Task<bool> ExistsAsync(int ticketId)
        {
            return await _context.Tickets
                .AnyAsync(t => t.TicketId == ticketId);
        }

        public async Task<bool> ExistsByTicketCodeAsync(string ticketCode)
        {
            return await _context.Tickets
                .AnyAsync(t => t.TicketCode == ticketCode);
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}