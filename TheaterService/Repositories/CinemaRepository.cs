using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TheaterService.Data;
using TheaterService.Models;
using TheaterService.Repositories.Interface;

namespace TheaterService.Repositories
{
    public class CinemaRepository : ICinemaRepository
    {
        private readonly TheaterDbContext _context;

        public CinemaRepository(TheaterDbContext context)
        {
            _context = context;
        }

        public async Task<Cinema?> GetByIdAsync(int cinemaId)
        {
            return await _context.Cinemas
                .FirstOrDefaultAsync(c => c.CinemaId == cinemaId);
        }

        public async Task<Cinema?> GetByIdWithRoomsAsync(int cinemaId)
        {
            return await _context.Cinemas
                .Include(c => c.Rooms!.Where(r => r.IsActive))
                .FirstOrDefaultAsync(c => c.CinemaId == cinemaId);
        }

        public async Task<List<Cinema>> GetAllAsync()
        {
            return await _context.Cinemas
                .Where(c => c.IsActive)
                .OrderBy(c => c.CinemaName)
                .ToListAsync();
        }

        public async Task<(List<Cinema> cinemas, int totalCount)> GetPagedAsync(
            int pageNumber, 
            int pageSize, 
            string? search = null, 
            bool? isActive = null)
        {
            var query = _context.Cinemas.AsQueryable();

            // Filter by search
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => 
                    c.CinemaName.Contains(search) || 
                    (c.Address != null && c.Address.Contains(search))
                );
            }

            // Filter by IsActive
            if (isActive.HasValue)
            {
                query = query.Where(c => c.IsActive == isActive.Value);
            }

            var totalCount = await query.CountAsync();

            var cinemas = await query
                .OrderBy(c => c.CinemaName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (cinemas, totalCount);
        }

        public async Task<Cinema> CreateAsync(Cinema cinema)
        {
            await _context.Cinemas.AddAsync(cinema);
            return cinema;
        }

        public async Task<bool> UpdateAsync(Cinema cinema)
        {
            cinema.UpdatedAt = DateTime.UtcNow;
            _context.Cinemas.Update(cinema);
            return true;
        }

        public async Task<bool> DeleteAsync(int cinemaId)
        {
            var cinema = await GetByIdAsync(cinemaId);
            if (cinema == null) return false;

            cinema.IsActive = false;
            cinema.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public async Task<bool> RestoreAsync(int cinemaId)
        {
            var cinema = await _context.Cinemas
                .FirstOrDefaultAsync(c => c.CinemaId == cinemaId);
            
            if (cinema == null) return false;

            cinema.IsActive = true;
            cinema.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public async Task<bool> ExistsAsync(int cinemaId)
        {
            return await _context.Cinemas
                .AnyAsync(c => c.CinemaId == cinemaId);
        }

        public async Task<bool> IsActiveAsync(int cinemaId)
        {
            return await _context.Cinemas
                .AnyAsync(c => c.CinemaId == cinemaId && c.IsActive);
        }

        public async Task<List<Cinema>> GetActiveCinemasAsync()
        {
            return await _context.Cinemas
                .Where(c => c.IsActive)
                .OrderBy(c => c.CinemaName)
                .ToListAsync();
        }

        public async Task<List<Cinema>> GetCinemasWithRoomsAsync()
        {
            return await _context.Cinemas
                .Include(c => c.Rooms!.Where(r => r.IsActive))
                .Where(c => c.IsActive)
                .OrderBy(c => c.CinemaName)
                .ToListAsync();
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}