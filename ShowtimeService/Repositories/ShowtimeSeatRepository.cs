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
    public class ShowtimeSeatRepository : IShowtimeSeatRepository
    {
        private readonly ShowtimeDbContext _context;

        public ShowtimeSeatRepository(ShowtimeDbContext context)
        {
            _context = context;
        }

        // ===== BASIC CRUD =====

        public async Task<ShowtimeSeat?> GetByIdAsync(int showtimeSeatId)
        {
            return await _context.ShowtimeSeats
                .FirstOrDefaultAsync(ss => ss.ShowtimeSeatId == showtimeSeatId);
        }

        public async Task<List<ShowtimeSeat>> GetByShowtimeIdAsync(int showtimeId)
        {
            return await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId)
                .OrderBy(ss => ss.SeatRow)
                .ThenBy(ss => ss.SeatNumber)
                .ToListAsync();
        }

        public async Task<List<ShowtimeSeat>> GetByIdsAsync(List<int> seatIds)
        {
            return await _context.ShowtimeSeats
                .Where(ss => seatIds.Contains(ss.ShowtimeSeatId))
                .ToListAsync();
        }

        public async Task BulkCreateAsync(List<ShowtimeSeat> seats)
        {
            await _context.ShowtimeSeats.AddRangeAsync(seats);
        }

        public async Task<bool> UpdateAsync(ShowtimeSeat seat)
        {
            seat.UpdatedAt = DateTime.UtcNow;
            _context.ShowtimeSeats.Update(seat);
            return true;
        }

        public async Task<bool> BulkUpdateAsync(List<ShowtimeSeat> seats)
        {
            foreach (var seat in seats)
            {
                seat.UpdatedAt = DateTime.UtcNow;
            }
            _context.ShowtimeSeats.UpdateRange(seats);
            return true;
        }

        // ===== QUERY BY STATUS =====

        public async Task<List<ShowtimeSeat>> GetAvailableSeatsAsync(int showtimeId)
        {
            return await GetSeatsByStatusAsync(showtimeId, "Available");
        }

        public async Task<List<ShowtimeSeat>> GetReservedSeatsAsync(int showtimeId)
        {
            return await GetSeatsByStatusAsync(showtimeId, "Reserved");
        }

        public async Task<List<ShowtimeSeat>> GetSoldSeatsAsync(int showtimeId)
        {
            return await GetSeatsByStatusAsync(showtimeId, "Sold");
        }

        public async Task<List<ShowtimeSeat>> GetSeatsByStatusAsync(int showtimeId, string status)
        {
            return await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId && ss.Status == status)
                .OrderBy(ss => ss.SeatRow)
                .ThenBy(ss => ss.SeatNumber)
                .ToListAsync();
        }

        // ===== QUERY BY USER =====

        public async Task<List<ShowtimeSeat>> GetReservedSeatsByUserAsync(int showtimeId, string userId)
        {
            return await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId &&
                            ss.Status == "Reserved" &&
                            ss.ReservedByUserId == userId)
                .ToListAsync();
        }

        public async Task<List<ShowtimeSeat>> GetExpiredReservationsAsync()
        {
            var now = DateTime.UtcNow;
            return await _context.ShowtimeSeats
                .Where(ss => ss.Status == "Reserved" &&
                            ss.ReservedUntil.HasValue &&
                            ss.ReservedUntil.Value < now)
                .ToListAsync();
        }

        // ===== CHECK AVAILABILITY =====

        public async Task<bool> AreSeatsAvailableAsync(int showtimeId, List<int> seatIds)
        {
            var seats = await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId &&
                            seatIds.Contains(ss.ShowtimeSeatId))
                .ToListAsync();

            // Kiểm tra tất cả ghế đều tồn tại và available
            if (seats.Count != seatIds.Count)
                return false;

            return seats.All(s => s.Status == "Available");
        }

        public async Task<Dictionary<int, string>> GetSeatStatusesAsync(int showtimeId, List<int> seatIds)
        {
            var seats = await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId &&
                            seatIds.Contains(ss.ShowtimeSeatId))
                .ToListAsync();

            return seats.ToDictionary(s => s.ShowtimeSeatId, s => s.Status);
        }

        // ===== COUNT =====

        public async Task<int> CountAvailableSeatsAsync(int showtimeId)
        {
            return await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId && ss.Status == "Available")
                .CountAsync();
        }

        public async Task<int> CountReservedSeatsAsync(int showtimeId)
        {
            return await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId && ss.Status == "Reserved")
                .CountAsync();
        }

        public async Task<int> CountSoldSeatsAsync(int showtimeId)
        {
            return await _context.ShowtimeSeats
                .Where(ss => ss.ShowtimeId == showtimeId && ss.Status == "Sold")
                .CountAsync();
        }

        // ===== CHECK EXISTS =====

        public async Task<bool> ExistsAsync(int showtimeSeatId)
        {
            return await _context.ShowtimeSeats
                .AnyAsync(ss => ss.ShowtimeSeatId == showtimeSeatId);
        }

        // Implement trong ShowtimeSeatRepository.cs
        public async Task<List<ShowtimeSeat>> GetAllActiveReservationsByUserAsync(string userId)
        {
            var now = DateTime.UtcNow;
            return await _context.ShowtimeSeats
                .Include(ss => ss.Showtime) // ✅ JOIN to get showtime info
                .Where(ss => ss.Status == "Reserved" &&
                            ss.ReservedByUserId == userId &&
                            ss.ReservedUntil.HasValue &&
                            ss.ReservedUntil.Value > now)
                .OrderBy(ss => ss.ShowtimeId)
                .ThenBy(ss => ss.SeatRow)
                .ThenBy(ss => ss.SeatNumber)
                .ToListAsync();
        }

        // ===== SAVE CHANGES =====

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}