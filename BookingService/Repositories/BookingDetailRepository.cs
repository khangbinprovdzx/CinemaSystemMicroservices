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
    public class BookingDetailRepository : IBookingDetailRepository
    {
        private readonly BookingDbContext _context;
        private readonly ILogger<BookingDetailRepository> _logger;

        public BookingDetailRepository(BookingDbContext context, ILogger<BookingDetailRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<BookingDetail?> GetByIdAsync(int bookingDetailId)
        {
            return await _context.BookingDetails
                .FirstOrDefaultAsync(bd => bd.BookingDetailId == bookingDetailId);
        }

        public async Task<List<BookingDetail>> GetByBookingIdAsync(int bookingId)
        {
            return await _context.BookingDetails
                .Where(bd => bd.BookingId == bookingId)
                .OrderBy(bd => bd.SeatLabel)
                .ToListAsync();
        }

        public async Task<List<BookingDetail>> GetByIdsAsync(List<int> bookingDetailIds)
        {
            return await _context.BookingDetails
                .Where(bd => bookingDetailIds.Contains(bd.BookingDetailId))
                .ToListAsync();
        }

        public async Task BulkCreateAsync(List<BookingDetail> bookingDetails)
        {
            await _context.BookingDetails.AddRangeAsync(bookingDetails);
        }

        public async Task<bool> UpdateAsync(BookingDetail bookingDetail)
        {
            _context.BookingDetails.Update(bookingDetail);
            return true;
        }

        public async Task<bool> DeleteAsync(int bookingDetailId)
        {
            var detail = await GetByIdAsync(bookingDetailId);
            if (detail == null) return false;

            _context.BookingDetails.Remove(detail);
            return true;
        }

        public async Task<bool> DeleteByBookingIdAsync(int bookingId)
        {
            var details = await GetByBookingIdAsync(bookingId);
            if (!details.Any()) return false;

            _context.BookingDetails.RemoveRange(details);
            return true;
        }

        public async Task<int> CountByBookingIdAsync(int bookingId)
        {
            return await _context.BookingDetails
                .Where(bd => bd.BookingId == bookingId)
                .CountAsync();
        }

        public async Task<decimal> GetTotalPriceByBookingIdAsync(int bookingId)
        {
            return await _context.BookingDetails
                .Where(bd => bd.BookingId == bookingId)
                .SumAsync(bd => bd.FinalPrice);
        }

        public async Task<List<int>> GetSeatIdsByBookingIdAsync(int bookingId)
        {
            return await _context.BookingDetails
                .Where(bd => bd.BookingId == bookingId)
                .Select(bd => bd.ShowtimeSeatId)
                .ToListAsync();
        }

        public async Task<bool> ExistsAsync(int bookingDetailId)
        {
            return await _context.BookingDetails
                .AnyAsync(bd => bd.BookingDetailId == bookingDetailId);
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}