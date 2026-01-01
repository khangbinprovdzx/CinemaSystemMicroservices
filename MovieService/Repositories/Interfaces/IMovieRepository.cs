using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IMovieRepository : IGenericRepository<Movie>
    {
        Task<Movie?> GetMovieDetailAsync(int movieId);
        Task<(IEnumerable<Movie> Movies, int TotalCount)> GetMoviesAsync(
            string? search,
            string? status,
            List<int>? genreIds,
            string? language,
            string? country,
            string? rating,
            int? yearFrom,
            int? yearTo,
            double? minRating,
            string sortBy,
            string sortOrder,
            int pageNumber,
            int pageSize);
        Task<IEnumerable<Movie>> GetTrendingMoviesAsync(int pageNumber, int pageSize);
        Task<IEnumerable<Movie>> GetTopRatedMoviesAsync(int pageNumber, int pageSize);
        Task<IEnumerable<Movie>> GetMoviesByGenreAsync(int genreId, int pageNumber, int pageSize);
        Task<IEnumerable<Movie>> GetMoviesByStatusAsync(string status, int pageNumber, int pageSize);
        Task<IEnumerable<Movie>> GetDeletedMoviesAsync(int pageNumber, int pageSize);
        Task IncrementViewCountAsync(int movieId);
        Task UpdateAverageRatingAsync(int movieId);
        Task<Movie?> GetMovieIncludingDeletedAsync(int movieId);

        // NEW METHODS FOR STAFF APIs
        Task<int> CountMoviesAsync();
        Task<int> CountMoviesByStatusAsync(string status);
        Task<long> GetTotalViewsAsync();
        Task<double> GetAverageRatingOverallAsync();
        Task<IEnumerable<Movie>> GetPopularMoviesByDateRangeAsync(DateTime from, DateTime to, int limit);
    }
}