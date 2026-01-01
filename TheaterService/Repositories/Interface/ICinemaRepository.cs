using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.Models;

namespace TheaterService.Repositories.Interface
{
    public interface ICinemaRepository
    {
        // Basic CRUD
        Task<Cinema?> GetByIdAsync(int cinemaId);
        Task<Cinema?> GetByIdWithRoomsAsync(int cinemaId);
        Task<List<Cinema>> GetAllAsync();
        Task<(List<Cinema> cinemas, int totalCount)> GetPagedAsync(int pageNumber, int pageSize, string? search = null, bool? isActive = null);
        Task<Cinema> CreateAsync(Cinema cinema);
        Task<bool> UpdateAsync(Cinema cinema);
        Task<bool> DeleteAsync(int cinemaId); // Soft delete
        Task<bool> RestoreAsync(int cinemaId);
        
        // Check exists
        Task<bool> ExistsAsync(int cinemaId);
        Task<bool> IsActiveAsync(int cinemaId);
        
        // Get with filters
        Task<List<Cinema>> GetActiveCinemasAsync();
        Task<List<Cinema>> GetCinemasWithRoomsAsync();
        
        // Save changes
        Task<bool> SaveChangesAsync();
    }
}