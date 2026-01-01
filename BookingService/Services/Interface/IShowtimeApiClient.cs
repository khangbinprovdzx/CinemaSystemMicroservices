using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.DTOs.External;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// HTTP Client để gọi ShowtimeService APIs
    /// ✅ Internal APIs: Dùng X-Api-Key header
    /// ✅ Public APIs: Dùng JWT Bearer token
    /// </summary>
    public interface IShowtimeApiClient
    {
        // ===== INTERNAL APIs (X-Api-Key) =====

        /// <summary>
        /// [INTERNAL] Validate showtime có hợp lệ không
        /// </summary>
        Task<ShowtimeValidationDto> ValidateShowtimeAsync(int showtimeId);

        /// <summary>
        /// [INTERNAL] Kiểm tra ghế available
        /// </summary>
        Task<SeatAvailabilityDto> CheckSeatAvailabilityAsync(
            int showtimeId, 
            List<int> seatIds);

        /// <summary>
        /// [INTERNAL] Confirm booking (Reserved → Sold)
        /// </summary>
        Task<bool> ConfirmBookingAsync(
            int showtimeId, 
            ConfirmBookingRequestDto dto);

        /// <summary>
        /// [INTERNAL] Cancel booking (Sold → Available)
        /// </summary>
        Task<bool> CancelBookingAsync(
            int showtimeId, 
            CancelBookingRequestDto dto);

        // ===== PUBLIC APIs (JWT Bearer Token) =====

        /// <summary>
        /// [PUBLIC] Reserve seats (giữ ghế 10 phút)
        /// ⚠️ Cần JWT token của user
        /// </summary>
        Task<ReservationResponseDto?> ReserveSeatsAsync(
            int showtimeId, 
            ReserveSeatsRequestDto dto, 
            string userId,
            string jwtToken); // ← Thêm JWT token

        /// <summary>
        /// [PUBLIC] Release seats (hủy giữ ghế)
        /// ⚠️ Cần JWT token của user
        /// </summary>
        Task<bool> ReleaseSeatsAsync(
            int showtimeId, 
            ReleaseSeatsRequestDto dto, 
            string userId,
            string jwtToken); // ← Thêm JWT token

        /// <summary>
        /// [PUBLIC] Lấy thông tin showtime detail
        /// </summary>
        Task<ShowtimeInfoDto?> GetShowtimeInfoAsync(int showtimeId);

        // ✅ NEW: Get user's reserved seats in a specific showtime
        Task<List<int>> GetReservedSeatIdsByUserAsync(
            int showtimeId,
            string userId);

        // ✅ NEW: Reset reservation timer
        Task<bool> ResetReservationTimerAsync(
            int showtimeId,
            List<int> seatIds,
            int newMinutes,
            string userId);

        /// <summary>
        /// [INTERNAL] Lấy chi tiết ghế theo danh sách ShowtimeSeatIds
        /// Dùng cho BookingService
        /// </summary>
        Task<List<ShowtimeSeatDto>> GetSeatDetailsAsync(
            int showtimeId,
            List<int> seatIds);    
    }
}