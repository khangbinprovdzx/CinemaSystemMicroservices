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
    public class RoomRepository : IRoomRepository
    {
        private readonly TheaterDbContext _context;

        public RoomRepository(TheaterDbContext context)
        {
            _context = context;
        }

        public async Task<Room?> GetByIdAsync(int roomId)
        {
            return await _context.Rooms
                .FirstOrDefaultAsync(r => r.RoomId == roomId);
        }

        public async Task<Room?> GetByIdWithCinemaAsync(int roomId)
        {
            return await _context.Rooms
                .Include(r => r.Cinema)
                .FirstOrDefaultAsync(r => r.RoomId == roomId);
        }

        public async Task<Room?> GetByIdWithSeatsAsync(int roomId)
        {
            return await _context.Rooms
                .Include(r => r.Cinema)
                .Include(r => r.SeatTemplates!)
                    .ThenInclude(s => s.SeatType)
                .FirstOrDefaultAsync(r => r.RoomId == roomId);
        }

        public async Task<List<Room>> GetAllAsync()
        {
            return await _context.Rooms
                .Include(r => r.Cinema)
                .Where(r => r.IsActive)
                .OrderBy(r => r.Cinema!.CinemaName)
                .ThenBy(r => r.RoomName)
                .ToListAsync();
        }

        public async Task<List<Room>> GetByCinemaIdAsync(int cinemaId)
        {
            return await _context.Rooms
                .Where(r => r.CinemaId == cinemaId && r.IsActive)
                .OrderBy(r => r.RoomName)
                .ToListAsync();
        }

        public async Task<(List<Room> rooms, int totalCount)> GetPagedAsync(
            int pageNumber, 
            int pageSize, 
            int? cinemaId = null, 
            bool? isActive = null)
        {
            var query = _context.Rooms
                .Include(r => r.Cinema)
                .AsQueryable();

            // Filter by CinemaId
            if (cinemaId.HasValue)
            {
                query = query.Where(r => r.CinemaId == cinemaId.Value);
            }

            // Filter by IsActive
            if (isActive.HasValue)
            {
                query = query.Where(r => r.IsActive == isActive.Value);
            }

            var totalCount = await query.CountAsync();

            var rooms = await query
                .OrderBy(r => r.Cinema!.CinemaName)
                .ThenBy(r => r.RoomName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (rooms, totalCount);
        }

        public async Task<Room> CreateAsync(Room room)
        {
            room.CreatedAt = DateTime.UtcNow;
            room.UpdatedAt = DateTime.UtcNow;
            await _context.Rooms.AddAsync(room);
            return room;
        }

        public async Task<bool> UpdateAsync(Room room)
        {
            room.UpdatedAt = DateTime.UtcNow;
            _context.Rooms.Update(room);
            return true;
        }

        public async Task<bool> DeleteAsync(int roomId)
        {
            var room = await GetByIdAsync(roomId);
            if (room == null) return false;

            room.IsActive = false;
            room.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public async Task<bool> RestoreAsync(int roomId)
        {
            var room = await _context.Rooms
                .FirstOrDefaultAsync(r => r.RoomId == roomId);
            
            if (room == null) return false;

            room.IsActive = true;
            room.UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public async Task<bool> ExistsAsync(int roomId)
        {
            return await _context.Rooms
                .AnyAsync(r => r.RoomId == roomId);
        }

        public async Task<bool> IsActiveAsync(int roomId)
        {
            return await _context.Rooms
                .AnyAsync(r => r.RoomId == roomId && r.IsActive);
        }

        public async Task<bool> ExistsInCinemaAsync(int cinemaId, string roomName)
        {
            return await _context.Rooms
                .AnyAsync(r => r.CinemaId == cinemaId && 
                              r.RoomName == roomName && 
                              r.IsActive);
        }

        public async Task<int> GetTotalSeatsAsync(int roomId)
        {
            var room = await GetByIdAsync(roomId);
            return room?.TotalSeats ?? 0;
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}