using System;
using System.Threading.Tasks;
using BookingService.DTOs.Statistics;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// Statistics service - Báo cáo & thống kê
    /// </summary>
    public interface IStatisticsService
    {
        /// <summary>
        /// API #9: Lấy thống kê booking
        /// </summary>
        Task<BookingStatisticsDto> GetBookingStatisticsAsync(
            DateTime fromDate, 
            DateTime toDate, 
            int? cinemaId = null);

        /// <summary>
        /// API #15: Lấy báo cáo doanh thu
        /// </summary>
        Task<RevenueReportDto> GetRevenueReportAsync(
            DateTime fromDate, 
            DateTime toDate, 
            string groupBy = "day");

        /// <summary>
        /// Lấy top phim phổ biến
        /// </summary>
        Task<System.Collections.Generic.List<PopularMovieDto>> GetPopularMoviesAsync(
            DateTime fromDate, 
            DateTime toDate, 
            int top = 10);

        /// <summary>
        /// Lấy giờ cao điểm
        /// </summary>
        Task<System.Collections.Generic.List<PeakHourDto>> GetPeakHoursAsync(
            DateTime fromDate, 
            DateTime toDate);
    }
}