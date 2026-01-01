using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.Statistics;
using MovieService.DTOs.Review;

namespace MovieService.Services.Interfaces
{
    public interface IStatisticsService
    {
        // Staff & Admin APIs
        Task<ApiResponseDto<MovieStatisticsDto>> GetMovieStatisticsAsync();
        Task<ApiResponseDto<DashboardDto>> GetDashboardStatisticsAsync();
        Task<ApiResponseDto<MovieStatisticsDto>> GetMovieReportAsync(DateTime from, DateTime to);
        Task<ApiResponseDto<List<ReviewDto>>> GetReviewReportAsync(DateTime from, DateTime to);
    }
}