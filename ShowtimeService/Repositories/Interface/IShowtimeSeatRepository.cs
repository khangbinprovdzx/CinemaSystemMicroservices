// ShowtimeService/Repositories/Interface/IShowtimeSeatRepository.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ShowtimeService.Models;

namespace ShowtimeService.Repositories.Interface
{
    public interface IShowtimeSeatRepository
    {
        // Basic CRUD
        Task<ShowtimeSeat?> GetByIdAsync(int showtimeSeatId);
        Task<List<ShowtimeSeat>> GetByShowtimeIdAsync(int showtimeId);
        Task<List<ShowtimeSeat>> GetByIdsAsync(List<int> seatIds);
        Task BulkCreateAsync(List<ShowtimeSeat> seats);
        Task<bool> UpdateAsync(ShowtimeSeat seat);
        Task<bool> BulkUpdateAsync(List<ShowtimeSeat> seats);

        // Query by status
        Task<List<ShowtimeSeat>> GetAvailableSeatsAsync(int showtimeId);
        Task<List<ShowtimeSeat>> GetReservedSeatsAsync(int showtimeId);
        Task<List<ShowtimeSeat>> GetSoldSeatsAsync(int showtimeId);
        Task<List<ShowtimeSeat>> GetSeatsByStatusAsync(int showtimeId, string status);

        // Query by user
        Task<List<ShowtimeSeat>> GetReservedSeatsByUserAsync(int showtimeId, string userId);
        Task<List<ShowtimeSeat>> GetExpiredReservationsAsync();
        
        // ✅ NEW: Get all active reservations by user (across all showtimes)
        Task<List<ShowtimeSeat>> GetAllActiveReservationsByUserAsync(string userId);

        // Check availability
        Task<bool> AreSeatsAvailableAsync(int showtimeId, List<int> seatIds);
        Task<Dictionary<int, string>> GetSeatStatusesAsync(int showtimeId, List<int> seatIds);

        // Count
        Task<int> CountAvailableSeatsAsync(int showtimeId);
        Task<int> CountReservedSeatsAsync(int showtimeId);
        Task<int> CountSoldSeatsAsync(int showtimeId);

        // Check exists
        Task<bool> ExistsAsync(int showtimeSeatId);

        // Save changes
        Task<bool> SaveChangesAsync();
    }
}