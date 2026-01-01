using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.Internal;
using MovieService.DTOs.Movie;

namespace MovieService.Services.Interfaces
{
    public interface IMovieService
    {
        // Customer APIs
        Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetMoviesAsync(MovieFilterDto filter);
        Task<ApiResponseDto<MovieDetailDto>> GetMovieByIdAsync(int movieId);
        Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetTrendingMoviesAsync(int pageNumber, int pageSize);
        Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetTopRatedMoviesAsync(int pageNumber, int pageSize);
        Task<ApiResponseDto<bool>> IncrementViewCountAsync(int movieId);
        
        // Admin APIs
        Task<ApiResponseDto<MovieDetailDto>> CreateMovieAsync(CreateMovieDto createDto);
        Task<ApiResponseDto<MovieDetailDto>> UpdateMovieAsync(int movieId, UpdateMovieDto updateDto);
        Task<ApiResponseDto<bool>> DeleteMovieAsync(int movieId);
        Task<ApiResponseDto<MovieDetailDto>> RestoreMovieAsync(int movieId);
        Task<ApiResponseDto<bool>> PermanentDeleteMovieAsync(int movieId);
        Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetDeletedMoviesAsync(int pageNumber, int pageSize);
        
        // Staff APIs
        Task<ApiResponseDto<MovieListDto>> UpdateMovieStatusAsync(int movieId, UpdateMovieStatusDto statusDto);
        Task<ApiResponseDto<List<MovieListDto>>> GetPopularMoviesAsync(DateTime from, DateTime to);
        // ===== INTERNAL APIs =====

        /// <summary>
        /// Lấy thông tin cơ bản phim (cho ShowtimeService)
        /// </summary>
        Task<MovieInfoDto?> GetMovieInfoForInternalAsync(int movieId);

        /// <summary>
        /// Validate phim có tồn tại và status = "NowShowing"
        /// </summary>
        Task<MovieValidationDto> ValidateMovieForInternalAsync(int movieId);

        /// <summary>
        /// Validate nhiều phim cùng lúc
        /// </summary>
        Task<Dictionary<int, bool>> ValidateMoviesBatchAsync(List<int> movieIds);
    }
}