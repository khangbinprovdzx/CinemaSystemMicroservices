using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.DTOs.External;
using BookingService.DTOs.Response;
using BookingService.Models;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// Service quản lý chi tiết từng ghế trong booking
    /// </summary>
    public interface IBookingDetailService
    {
        // ===== CREATE =====

        /// <summary>
        /// Tạo booking details từ reserved seats data (từ ShowtimeService)
        /// </summary>
        Task<List<BookingDetail>> CreateBookingDetailsAsync(
            int bookingId,
            decimal showtimeBasePrice,
            List<ReservedSeatDto> reservedSeats);

        // ===== QUERY =====

        /// <summary>
        /// Lấy booking details theo booking ID
        /// </summary>
        Task<List<BookingDetail>> GetByBookingIdAsync(int bookingId);

        /// <summary>
        /// Lấy seat IDs theo booking ID
        /// </summary>
        Task<List<int>> GetSeatIdsByBookingIdAsync(int bookingId);

        // ===== CALCULATION =====

        /// <summary>
        /// Tính tổng giá từ booking details
        /// </summary>
        Task<decimal> CalculateTotalPriceAsync(int bookingId);

        /// <summary>
        /// Tính số lượng ghế
        /// </summary>
        Task<int> GetTotalSeatsAsync(int bookingId);

        // ===== MAPPING =====

        /// <summary>
        /// Convert BookingDetail entities → BookingSeatDto list
        /// </summary>
        List<BookingSeatDto> MapToBookingSeatDtos(List<BookingDetail> bookingDetails);

        /// <summary>
        /// Convert single BookingDetail → BookingSeatDto
        /// </summary>
        BookingSeatDto MapToBookingSeatDto(BookingDetail bookingDetail);

        // ===== DELETE =====

        /// <summary>
        /// Xóa tất cả booking details của một booking
        /// </summary>
        Task<bool> DeleteByBookingIdAsync(int bookingId);
    }
}