using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.Models;

namespace TheaterService.Repositories.Interface
{
    public interface ISeatTypeRepository
    {
        // Basic CRUD
        Task<SeatType?> GetByIdAsync(int seatTypeId);
        Task<SeatType?> GetByNameAsync(string typeName);
        Task<List<SeatType>> GetAllAsync();
        Task<SeatType> CreateAsync(SeatType seatType);
        Task<bool> UpdateAsync(SeatType seatType);
        Task<bool> DeleteAsync(int seatTypeId);
        
        // Check exists
        Task<bool> ExistsAsync(int seatTypeId);
        Task<bool> ExistsByNameAsync(string typeName);
        Task<bool> IsUsedAsync(int seatTypeId); // Kiểm tra có ghế nào đang dùng không
        
        // Get statistics
        Task<int> CountSeatsUsingTypeAsync(int seatTypeId);
        
        // Save changes
        Task<bool> SaveChangesAsync();
    }
}