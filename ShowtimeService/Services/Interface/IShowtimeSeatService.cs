using System.Collections.Generic;
using System.Threading.Tasks;
using ShowtimeService.DTOs.Seat;

namespace ShowtimeService.Services.Interface
{
    public interface IShowtimeSeatService
    {
        /// <summary>
        /// Tạo ghế tự động cho showtime mới (copy từ TheaterService)
        /// </summary>
        Task<bool> GenerateSeatsForShowtimeAsync(int showtimeId, int roomId, decimal basePrice);

        /// <summary>
        /// Lấy danh sách ghế của showtime
        /// </summary>
        Task<List<ShowtimeSeatDto>> GetSeatsByShowtimeAsync(
            int showtimeId, 
            string? userId = null);

        /// <summary>
        /// Reserve ghế
        /// </summary>
        Task<bool> ReserveSeatsAsync(int showtimeId, List<int> seatIds, string userId, int reservationMinutes);

        /// <summary>
        /// Release ghế
        /// </summary>
        Task<bool> ReleaseSeatsAsync(int showtimeId, List<int> seatIds, string userId);

        /// <summary>
        /// Confirm booking (chuyển từ Reserved → Sold)
        /// </summary>
        Task<bool> ConfirmSeatsAsync(int showtimeId, List<int> seatIds, int bookingId);

        /// <summary>
        /// Cancel booking (chuyển từ Sold → Available)
        /// </summary>
        Task<bool> CancelSeatsAsync(int showtimeId, List<int> seatIds);

        /// <summary>
        /// Kiểm tra ghế available
        /// </summary>
        Task<bool> AreSeatsAvailableAsync(int showtimeId, List<int> seatIds);

        /// <summary>
        /// Release expired reservations (Background Job)
        /// </summary>
        Task<int> ReleaseExpiredReservationsAsync();
    }
}