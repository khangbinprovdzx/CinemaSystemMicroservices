using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.Showtime;
using ShowtimeService.DTOs.Seat;
using ShowtimeService.DTOs.Statistics;
using ShowtimeService.DTOs.Internal;

namespace ShowtimeService.Services.Interface
{
    public interface IShowtimeService
    {
        // ===== PUBLIC APIs =====
        
        /// <summary>
        /// Lấy danh sách suất chiếu với filter
        /// </summary>
        Task<PaginatedResultDto<ShowtimeDto>> GetShowtimesAsync(ShowtimeFilterDto filter);

        /// <summary>
        /// Lấy chi tiết 1 suất chiếu
        /// </summary>
        Task<ShowtimeDetailDto?> GetShowtimeByIdAsync(int showtimeId);

        /// <summary>
        /// Lấy sơ đồ ghế của suất chiếu
        /// </summary>
        Task<ShowtimeSeatsDto?> GetShowtimeSeatsAsync(int showtimeId, string? userId = null);

        /// <summary>
        /// Lấy suất chiếu theo phim (group theo ngày, rạp)
        /// </summary>
        Task<List<ShowtimeGroupDto>> GetShowtimesByMovieAsync(int movieId, DateTime? fromDate = null, DateTime? toDate = null);

        /// <summary>
        /// Lấy suất chiếu theo rạp (group theo ngày, phim)
        /// </summary>
        Task<List<ShowtimeGroupDto>> GetShowtimesByCinemaAsync(int cinemaId, DateTime? date = null);

        /// <summary>
        /// Giữ ghế tạm (5-10 phút)
        /// </summary>
        Task<ReservationDto?> ReserveSeatsAsync(int showtimeId, ReserveSeatsDto dto, string userId);

        /// <summary>
        /// Hủy giữ ghế
        /// </summary>
        Task<bool> ReleaseSeatsAsync(int showtimeId, ReleaseSeatsDto dto, string userId);

        // ===== STAFF APIs =====

        /// <summary>
        /// Thống kê suất chiếu
        /// </summary>
        Task<ShowtimeStatisticsDto> GetShowtimeStatisticsAsync(DateTime fromDate, DateTime toDate);

        /// <summary>
        /// Xem tỷ lệ lấp đầy suất chiếu
        /// </summary>
        Task<List<OccupancyDto>> GetOccupancyRatesAsync(int? cinemaId = null, DateTime? date = null);

        /// <summary>
        /// Cập nhật trạng thái suất chiếu
        /// </summary>
        Task<ShowtimeDto?> UpdateShowtimeStatusAsync(int showtimeId, UpdateShowtimeStatusDto dto);

        // ===== ADMIN APIs =====

        /// <summary>
        /// Tạo suất chiếu mới (auto tạo ShowtimeSeats)
        /// </summary>
        Task<ShowtimeDetailDto?> CreateShowtimeAsync(CreateShowtimeDto dto);

        /// <summary>
        /// Cập nhật suất chiếu
        /// </summary>
        Task<ShowtimeDetailDto?> UpdateShowtimeAsync(int showtimeId, UpdateShowtimeDto dto);

        /// <summary>
        /// Xóa suất chiếu (chỉ nếu chưa có booking)
        /// </summary>
        Task<bool> DeleteShowtimeAsync(int showtimeId);

        /// <summary>
        /// Tạo nhiều suất chiếu cùng lúc
        /// </summary>
        Task<List<ShowtimeDto>> BulkCreateShowtimesAsync(BulkCreateShowtimeDto dto);

        /// <summary>
        /// Kiểm tra xung đột lịch chiếu
        /// </summary>
        Task<List<ShowtimeDto>> CheckScheduleConflictsAsync(int roomId, DateTime fromTime, DateTime toTime);
        /// <summary>
        /// API #16: Cập nhật giá linh hoạt (theo ngày lễ, giờ vàng...)
        /// </summary>
        Task<ShowtimeDto?> UpdateShowtimePricingAsync(int showtimeId, UpdateShowtimePricingDto dto);

        // ===== INTERNAL APIs =====

        /// <summary>
        /// BookingService xác nhận đặt vé thành công
        /// </summary>
        Task<bool> ConfirmBookingAsync(int showtimeId, ConfirmBookingDto dto);

        /// <summary>
        /// BookingService hủy booking
        /// </summary>
        Task<bool> CancelBookingAsync(int showtimeId, CancelBookingDto dto);

        /// <summary>
        /// Validate suất chiếu
        /// </summary>
        Task<ShowtimeValidationDto> ValidateShowtimeAsync(int showtimeId);

        /// <summary>
        /// Kiểm tra ghế available
        /// </summary>
        Task<SeatAvailabilityDto> CheckSeatAvailabilityAsync(int showtimeId, List<int> seatIds);

        /// <summary>
        /// [INTERNAL] Lấy danh sách SeatIds đang được user giữ trong 1 showtime
        /// </summary>
        Task<List<int>> GetReservedSeatIdsByUserAsync(int showtimeId, string userId);

        /// <summary>
        /// [INTERNAL] Lấy chi tiết ghế theo danh sách ShowtimeSeatIds
        /// </summary>
        Task<List<ShowtimeSeatDto>> GetSeatsByIdsAsync(
            int showtimeId,
            List<int> seatIds);
    }
}