using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TheaterService.Data;
using TheaterService.Models;
using TheaterService.Repositories.Interface;

namespace TheaterService.Repositories
{
    public class SeatTemplateRepository : ISeatTemplateRepository
    {
        private readonly TheaterDbContext _context;

        public SeatTemplateRepository(TheaterDbContext context)
        {
            _context = context;
        }

        public async Task<SeatTemplate?> GetByIdAsync(int seatTemplateId)
        {
            return await _context.SeatTemplates
                .FirstOrDefaultAsync(s => s.SeatTemplateId == seatTemplateId);
        }

        public async Task<SeatTemplate?> GetByIdWithDetailsAsync(int seatTemplateId)
        {
            return await _context.SeatTemplates
                .Include(s => s.Room)
                    .ThenInclude(r => r!.Cinema)
                .Include(s => s.SeatType)
                .FirstOrDefaultAsync(s => s.SeatTemplateId == seatTemplateId);
        }

        public async Task<List<SeatTemplate>> GetByRoomIdAsync(int roomId)
        {
            return await _context.SeatTemplates
                .Where(s => s.RoomId == roomId)
                .OrderBy(s => s.SeatRow)
                .ThenBy(s => s.SeatNumber)
                .ToListAsync();
        }

        public async Task<List<SeatTemplate>> GetByRoomIdWithDetailsAsync(int roomId)
        {
            return await _context.SeatTemplates
                .Include(s => s.SeatType)
                .Where(s => s.RoomId == roomId)
                .OrderBy(s => s.SeatRow)
                .ThenBy(s => s.SeatNumber)
                .ToListAsync();
        }

        public async Task<SeatTemplate> CreateAsync(SeatTemplate seatTemplate)
        {
            await _context.SeatTemplates.AddAsync(seatTemplate);
            return seatTemplate;
        }

        public async Task BulkCreateAsync(List<SeatTemplate> seatTemplates)
        {
            await _context.SeatTemplates.AddRangeAsync(seatTemplates);
        }

        public async Task<bool> UpdateAsync(SeatTemplate seatTemplate)
        {
            _context.SeatTemplates.Update(seatTemplate);
            return true;
        }

        public async Task<bool> DeleteAsync(int seatTemplateId)
        {
            var seatTemplate = await GetByIdAsync(seatTemplateId);
            if (seatTemplate == null) return false;

            _context.SeatTemplates.Remove(seatTemplate);
            return true;
        }

        public async Task<bool> ExistsAsync(int seatTemplateId)
        {
            return await _context.SeatTemplates
                .AnyAsync(s => s.SeatTemplateId == seatTemplateId);
        }

        public async Task<bool> ExistsInRoomAsync(int roomId, string seatRow, int seatNumber)
        {
            return await _context.SeatTemplates
                .AnyAsync(s => s.RoomId == roomId && 
                              s.SeatRow == seatRow && 
                              s.SeatNumber == seatNumber);
        }

        public async Task<bool> BulkUpdateSeatTypeAsync(List<int> seatTemplateIds, int newSeatTypeId)
        {
            var seatTemplates = await _context.SeatTemplates
                .Where(s => seatTemplateIds.Contains(s.SeatTemplateId))
                .ToListAsync();

            foreach (var seat in seatTemplates)
            {
                seat.SeatTypeId = newSeatTypeId;
            }

            return true;
        }

        public async Task<bool> BulkUpdateIsActiveAsync(List<int> seatTemplateIds, bool isActive)
        {
            var seatTemplates = await _context.SeatTemplates
                .Where(s => seatTemplateIds.Contains(s.SeatTemplateId))
                .ToListAsync();

            foreach (var seat in seatTemplates)
            {
                seat.IsActive = isActive;
            }

            return true;
        }

        public async Task<List<SeatTemplate>> GetByRowAsync(int roomId, string seatRow)
        {
            return await _context.SeatTemplates
                .Include(s => s.SeatType)
                .Where(s => s.RoomId == roomId && s.SeatRow == seatRow)
                .OrderBy(s => s.SeatNumber)
                .ToListAsync();
        }

        public async Task<List<SeatTemplate>> GetBySeatTypeAsync(int roomId, int seatTypeId)
        {
            return await _context.SeatTemplates
                .Where(s => s.RoomId == roomId && s.SeatTypeId == seatTypeId)
                .OrderBy(s => s.SeatRow)
                .ThenBy(s => s.SeatNumber)
                .ToListAsync();
        }

        public async Task<int> CountByRoomIdAsync(int roomId)
        {
            return await _context.SeatTemplates
                .Where(s => s.RoomId == roomId)
                .CountAsync();
        }

        public async Task<int> CountActiveSeatsByRoomIdAsync(int roomId)
        {
            return await _context.SeatTemplates
                .Where(s => s.RoomId == roomId && s.IsActive)
                .CountAsync();
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}