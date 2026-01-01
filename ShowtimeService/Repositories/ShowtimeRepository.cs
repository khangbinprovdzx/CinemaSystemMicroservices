using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ShowtimeService.Data;
using ShowtimeService.Models;
using ShowtimeService.Repositories.Interface;

namespace ShowtimeService.Repositories
{
    public class ShowtimeRepository : IShowtimeRepository
    {
        private readonly ShowtimeDbContext _context;

        public ShowtimeRepository(ShowtimeDbContext context)
        {
            _context = context;
        }

        // ===== BASIC CRUD =====

        public async Task<Showtime?> GetByIdAsync(int showtimeId)
        {
            return await _context.Showtimes
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);
        }

        public async Task<Showtime?> GetByIdWithSeatsAsync(int showtimeId)
        {
            return await _context.Showtimes
                .Include(s => s.ShowtimeSeats)
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);
        }

        public async Task<List<Showtime>> GetAllAsync()
        {
            return await _context.Showtimes
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<Showtime> CreateAsync(Showtime showtime)
        {
            await _context.Showtimes.AddAsync(showtime);
            return showtime;
        }

        public async Task<bool> UpdateAsync(Showtime showtime)
        {
            showtime.UpdatedAt = DateTime.UtcNow;
            _context.Showtimes.Update(showtime);
            return true;
        }

        public async Task<bool> DeleteAsync(int showtimeId)
        {
            var showtime = await GetByIdAsync(showtimeId);
            if (showtime == null) return false;

            _context.Showtimes.Remove(showtime);
            return true;
        }

        // ===== QUERY WITH FILTERS =====

        public async Task<(List<Showtime> showtimes, int totalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            int? movieId = null,
            int? cinemaId = null,
            int? roomId = null,
            DateTime? date = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null,
            bool? hasAvailableSeats = null)
        {
            var query = _context.Showtimes.AsQueryable();

            // Filter by MovieId
            if (movieId.HasValue)
                query = query.Where(s => s.MovieId == movieId.Value);

            // Filter by CinemaId
            if (cinemaId.HasValue)
                query = query.Where(s => s.CinemaId == cinemaId.Value);

            // Filter by RoomId
            if (roomId.HasValue)
                query = query.Where(s => s.RoomId == roomId.Value);

            // Filter by specific date
            if (date.HasValue)
            {
                var dateOnly = date.Value.Date;
                query = query.Where(s => s.StartTime.Date == dateOnly);
            }

            // Filter by date range
            if (fromDate.HasValue)
                query = query.Where(s => s.StartTime >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(s => s.StartTime <= toDate.Value);

            // Filter by Status
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(s => s.Status == status);

            // Filter by available seats
            if (hasAvailableSeats.HasValue && hasAvailableSeats.Value)
                query = query.Where(s => s.AvailableSeats > 0);

            var totalCount = await query.CountAsync();

            var showtimes = await query
                .OrderBy(s => s.StartTime)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (showtimes, totalCount);
        }

        // ===== GET BY MOVIE/CINEMA =====

        public async Task<List<Showtime>> GetByMovieIdAsync(int movieId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.Showtimes
                .Where(s => s.MovieId == movieId && s.Status == "Active");

            if (fromDate.HasValue)
                query = query.Where(s => s.StartTime >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(s => s.StartTime <= toDate.Value);

            return await query
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<List<Showtime>> GetByCinemaIdAsync(int cinemaId, DateTime? date = null)
        {
            var query = _context.Showtimes
                .Where(s => s.CinemaId == cinemaId && s.Status == "Active");

            if (date.HasValue)
            {
                var dateOnly = date.Value.Date;
                query = query.Where(s => s.StartTime.Date == dateOnly);
            }

            return await query
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<List<Showtime>> GetByRoomIdAsync(int roomId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.Showtimes
                .Where(s => s.RoomId == roomId);

            if (fromDate.HasValue)
                query = query.Where(s => s.StartTime >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(s => s.StartTime <= toDate.Value);

            return await query
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        // ===== CHECK CONFLICTS =====

        public async Task<List<Showtime>> GetConflictingShowtimesAsync(
            int roomId,
            DateTime startTime,
            DateTime endTime,
            int? excludeShowtimeId = null)
        {
            var query = _context.Showtimes
                .Where(s => s.RoomId == roomId &&
                           s.Status != "Cancelled" &&
                           // Check overlap: (start1 < end2) AND (end1 > start2)
                           s.StartTime < endTime &&
                           s.EndTime > startTime);

            if (excludeShowtimeId.HasValue)
                query = query.Where(s => s.ShowtimeId != excludeShowtimeId.Value);

            return await query.ToListAsync();
        }

        public async Task<bool> HasConflictAsync(
            int roomId,
            DateTime startTime,
            DateTime endTime,
            int? excludeShowtimeId = null)
        {
            var conflicts = await GetConflictingShowtimesAsync(roomId, startTime, endTime, excludeShowtimeId);
            return conflicts.Any();
        }

        // ===== STATISTICS =====

        public async Task<int> CountByStatusAsync(string status)
        {
            return await _context.Showtimes
                .Where(s => s.Status == status)
                .CountAsync();
        }

        public async Task<int> CountByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            return await _context.Showtimes
                .Where(s => s.StartTime >= fromDate && s.StartTime <= toDate)
                .CountAsync();
        }

        public async Task<decimal> GetTotalRevenueAsync(DateTime fromDate, DateTime toDate)
        {
            // Revenue = Tổng giá của tất cả ghế đã bán
            var revenue = await _context.ShowtimeSeats
                .Where(ss => ss.Showtime.StartTime >= fromDate &&
                            ss.Showtime.StartTime <= toDate &&
                            ss.Status == "Sold")
                .SumAsync(ss => ss.FinalPrice);

            return revenue;
        }

        // ===== CHECK EXISTS =====

        public async Task<bool> ExistsAsync(int showtimeId)
        {
            return await _context.Showtimes
                .AnyAsync(s => s.ShowtimeId == showtimeId);
        }

        public async Task<bool> CanDeleteAsync(int showtimeId)
        {
            // Kiểm tra xem có ghế nào đã sold chưa
            var hasSoldSeats = await _context.ShowtimeSeats
                .AnyAsync(ss => ss.ShowtimeId == showtimeId && ss.Status == "Sold");

            return !hasSoldSeats;
        }

        // ===== SAVE CHANGES =====

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}