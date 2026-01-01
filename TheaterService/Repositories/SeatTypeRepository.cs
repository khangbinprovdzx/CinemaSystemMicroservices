using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TheaterService.Data;
using TheaterService.Models;
using TheaterService.Repositories.Interface;

namespace TheaterService.Repositories
{
    public class SeatTypeRepository : ISeatTypeRepository
    {
        private readonly TheaterDbContext _context;

        public SeatTypeRepository(TheaterDbContext context)
        {
            _context = context;
        }

        public async Task<SeatType?> GetByIdAsync(int seatTypeId)
        {
            return await _context.SeatTypes
                .FirstOrDefaultAsync(st => st.SeatTypeId == seatTypeId);
        }

        public async Task<SeatType?> GetByNameAsync(string typeName)
        {
            return await _context.SeatTypes
                .FirstOrDefaultAsync(st => st.TypeName == typeName);
        }

        public async Task<List<SeatType>> GetAllAsync()
        {
            return await _context.SeatTypes
                .OrderBy(st => st.ExtraPrice)
                .ToListAsync();
        }

        public async Task<SeatType> CreateAsync(SeatType seatType)
        {
            await _context.SeatTypes.AddAsync(seatType);
            return seatType;
        }

        public async Task<bool> UpdateAsync(SeatType seatType)
        {
            _context.SeatTypes.Update(seatType);
            return true;
        }

        public async Task<bool> DeleteAsync(int seatTypeId)
        {
            var seatType = await GetByIdAsync(seatTypeId);
            if (seatType == null) return false;

            _context.SeatTypes.Remove(seatType);
            return true;
        }

        public async Task<bool> ExistsAsync(int seatTypeId)
        {
            return await _context.SeatTypes
                .AnyAsync(st => st.SeatTypeId == seatTypeId);
        }

        public async Task<bool> ExistsByNameAsync(string typeName)
        {
            return await _context.SeatTypes
                .AnyAsync(st => st.TypeName == typeName);
        }

        public async Task<bool> IsUsedAsync(int seatTypeId)
        {
            return await _context.SeatTemplates
                .AnyAsync(s => s.SeatTypeId == seatTypeId);
        }

        public async Task<int> CountSeatsUsingTypeAsync(int seatTypeId)
        {
            return await _context.SeatTemplates
                .Where(s => s.SeatTypeId == seatTypeId)
                .CountAsync();
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
