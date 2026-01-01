using System.Collections.Generic;
using System.Threading.Tasks;
using TheaterService.Models;

namespace TheaterService.Repositories.Interface
{
    public interface ISeatTemplateRepository
    {
        // Basic CRUD
        Task<SeatTemplate?> GetByIdAsync(int seatTemplateId);
        Task<SeatTemplate?> GetByIdWithDetailsAsync(int seatTemplateId);
        Task<List<SeatTemplate>> GetByRoomIdAsync(int roomId);
        Task<List<SeatTemplate>> GetByRoomIdWithDetailsAsync(int roomId);
        Task<SeatTemplate> CreateAsync(SeatTemplate seatTemplate);
        Task BulkCreateAsync(List<SeatTemplate> seatTemplates);
        Task<bool> UpdateAsync(SeatTemplate seatTemplate);
        Task<bool> DeleteAsync(int seatTemplateId);
        
        // Check exists
        Task<bool> ExistsAsync(int seatTemplateId);
        Task<bool> ExistsInRoomAsync(int roomId, string seatRow, int seatNumber);
        
        // Bulk operations
        Task<bool> BulkUpdateSeatTypeAsync(List<int> seatTemplateIds, int newSeatTypeId);
        Task<bool> BulkUpdateIsActiveAsync(List<int> seatTemplateIds, bool isActive);
        
        // Get by filters
        Task<List<SeatTemplate>> GetByRowAsync(int roomId, string seatRow);
        Task<List<SeatTemplate>> GetBySeatTypeAsync(int roomId, int seatTypeId);
        Task<int> CountByRoomIdAsync(int roomId);
        Task<int> CountActiveSeatsByRoomIdAsync(int roomId);
        
        // Save changes
        Task<bool> SaveChangesAsync();
    }
}