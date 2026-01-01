using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ShowtimeService.Models;

namespace ShowtimeService.Repositories.Interface
{
    public interface IShowtimeRepository
    {
        // Basic CRUD
        Task<Showtime?> GetByIdAsync(int showtimeId);
        Task<Showtime?> GetByIdWithSeatsAsync(int showtimeId);
        Task<List<Showtime>> GetAllAsync();
        Task<Showtime> CreateAsync(Showtime showtime);
        Task<bool> UpdateAsync(Showtime showtime);
        Task<bool> DeleteAsync(int showtimeId);

        // Query with filters
        Task<(List<Showtime> showtimes, int totalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            int? movieId = null,
            int? cinemaId = null,
            int? roomId = null,
            DateTime? date = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null,
            bool? hasAvailableSeats = null);

        // Get by Movie/Cinema
        Task<List<Showtime>> GetByMovieIdAsync(int movieId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<List<Showtime>> GetByCinemaIdAsync(int cinemaId, DateTime? date = null);
        Task<List<Showtime>> GetByRoomIdAsync(int roomId, DateTime? fromDate = null, DateTime? toDate = null);

        // Check conflicts
        Task<List<Showtime>> GetConflictingShowtimesAsync(int roomId, DateTime startTime, DateTime endTime, int? excludeShowtimeId = null);
        Task<bool> HasConflictAsync(int roomId, DateTime startTime, DateTime endTime, int? excludeShowtimeId = null);

        // Statistics
        Task<int> CountByStatusAsync(string status);
        Task<int> CountByDateRangeAsync(DateTime fromDate, DateTime toDate);
        Task<decimal> GetTotalRevenueAsync(DateTime fromDate, DateTime toDate);

        // Check exists
        Task<bool> ExistsAsync(int showtimeId);
        Task<bool> CanDeleteAsync(int showtimeId); // Kiểm tra có booking nào chưa

        // Save changes
        Task<bool> SaveChangesAsync();
    }
}