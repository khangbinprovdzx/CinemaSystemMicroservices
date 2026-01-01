using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.Models;

namespace TheaterService.Repositories.Interface
{
    public interface IRoomRepository
    {
        // Basic CRUD
        Task<Room?> GetByIdAsync(int roomId);
        Task<Room?> GetByIdWithCinemaAsync(int roomId);
        Task<Room?> GetByIdWithSeatsAsync(int roomId);
        Task<List<Room>> GetAllAsync();
        Task<List<Room>> GetByCinemaIdAsync(int cinemaId);
        Task<(List<Room> rooms, int totalCount)> GetPagedAsync(int pageNumber, int pageSize, int? cinemaId = null, bool? isActive = null);
        Task<Room> CreateAsync(Room room);
        Task<bool> UpdateAsync(Room room);
        Task<bool> DeleteAsync(int roomId); // Soft delete
        Task<bool> RestoreAsync(int roomId);
        
        // Check exists
        Task<bool> ExistsAsync(int roomId);
        Task<bool> IsActiveAsync(int roomId);
        Task<bool> ExistsInCinemaAsync(int cinemaId, string roomName);
        
        // Get room info
        Task<int> GetTotalSeatsAsync(int roomId);
        
        // Save changes
        Task<bool> SaveChangesAsync();
    }
}