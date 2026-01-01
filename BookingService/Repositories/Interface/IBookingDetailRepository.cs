using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.Models;

namespace BookingService.Repositories.Interface
{
    public interface IBookingDetailRepository
    {
        // ===== BASIC CRUD =====
        Task<BookingDetail?> GetByIdAsync(int bookingDetailId);
        Task<List<BookingDetail>> GetByBookingIdAsync(int bookingId);
        Task<List<BookingDetail>> GetByIdsAsync(List<int> bookingDetailIds);
        Task BulkCreateAsync(List<BookingDetail> bookingDetails);
        Task<bool> UpdateAsync(BookingDetail bookingDetail);
        Task<bool> DeleteAsync(int bookingDetailId);
        Task<bool> DeleteByBookingIdAsync(int bookingId); // Delete all details của 1 booking

        // ===== QUERY =====
        Task<int> CountByBookingIdAsync(int bookingId);
        Task<decimal> GetTotalPriceByBookingIdAsync(int bookingId);
        Task<List<int>> GetSeatIdsByBookingIdAsync(int bookingId); // Lấy danh sách ShowtimeSeatIds

        // ===== CHECK EXISTS =====
        Task<bool> ExistsAsync(int bookingDetailId);

        // ===== SAVE CHANGES =====
        Task<bool> SaveChangesAsync();
    }
}