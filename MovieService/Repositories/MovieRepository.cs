using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class MovieRepository : GenericRepository<Movie>, IMovieRepository
    {
        public MovieRepository(MovieDbContext context) : base(context) { }

        public async Task<Movie?> GetMovieDetailAsync(int movieId)
        {
            return await _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .Include(m => m.MoviePersons)
                    .ThenInclude(mp => mp.Person)
                .Include(m => m.MovieImages)
                .Include(m => m.Reviews.Take(5))
                .FirstOrDefaultAsync(m => m.MovieId == movieId);
        }

        public async Task<(IEnumerable<Movie> Movies, int TotalCount)> GetMoviesAsync(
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
            int pageSize)
        {
            var query = _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .AsQueryable();

            // Filters
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(m => m.Title.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(m => m.Status == status);
            }

            if (genreIds != null && genreIds.Any())
            {
                query = query.Where(m => m.MovieGenres.Any(mg => genreIds.Contains(mg.GenreId)));
            }

            if (!string.IsNullOrEmpty(language))
            {
                query = query.Where(m => m.Language == language);
            }

            if (!string.IsNullOrEmpty(country))
            {
                query = query.Where(m => m.Country == country);
            }

            if (!string.IsNullOrEmpty(rating))
            {
                query = query.Where(m => m.Rating == rating);
            }

            if (yearFrom.HasValue)
            {
                query = query.Where(m => m.ReleaseDate.Year >= yearFrom.Value);
            }

            if (yearTo.HasValue)
            {
                query = query.Where(m => m.ReleaseDate.Year <= yearTo.Value);
            }

            if (minRating.HasValue)
            {
                query = query.Where(m => m.AverageRating >= minRating.Value);
            }

            // Total count before pagination
            var totalCount = await query.CountAsync();

            // Sorting
            query = sortBy.ToLower() switch
            {
                "title" => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(m => m.Title) 
                    : query.OrderByDescending(m => m.Title),
                "averagerating" => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(m => m.AverageRating) 
                    : query.OrderByDescending(m => m.AverageRating),
                "viewcount" => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(m => m.ViewCount) 
                    : query.OrderByDescending(m => m.ViewCount),
                _ => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(m => m.ReleaseDate) 
                    : query.OrderByDescending(m => m.ReleaseDate)
            };

            // Pagination
            var movies = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (movies, totalCount);
        }

        public async Task<IEnumerable<Movie>> GetTrendingMoviesAsync(int pageNumber, int pageSize)
        {
            return await _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .OrderByDescending(m => m.ViewCount)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<Movie>> GetTopRatedMoviesAsync(int pageNumber, int pageSize)
        {
            return await _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .Where(m => m.TotalReviews > 0)
                .OrderByDescending(m => m.AverageRating)
                .ThenByDescending(m => m.TotalReviews)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<Movie>> GetMoviesByGenreAsync(int genreId, int pageNumber, int pageSize)
        {
            return await _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .Where(m => m.MovieGenres.Any(mg => mg.GenreId == genreId))
                .OrderByDescending(m => m.ReleaseDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<Movie>> GetMoviesByStatusAsync(string status, int pageNumber, int pageSize)
        {
            return await _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .Where(m => m.Status == status)
                .OrderByDescending(m => m.ReleaseDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<Movie>> GetDeletedMoviesAsync(int pageNumber, int pageSize)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .Include(m => m.MovieGenres)  // ✅ Đảm bảo có dòng này
                    .ThenInclude(mg => mg.Genre)
                .Where(m => m.IsDeleted)
                .OrderByDescending(m => m.DeletedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task IncrementViewCountAsync(int movieId)
        {
            var movie = await _dbSet.FindAsync(movieId);
            if (movie != null)
            {
                movie.ViewCount++;
                _dbSet.Update(movie);
            }
        }

        public async Task UpdateAverageRatingAsync(int movieId)
        {
            var movie = await _dbSet
                .Include(m => m.Reviews)
                .FirstOrDefaultAsync(m => m.MovieId == movieId);

            if (movie != null && movie.Reviews.Any())
            {
                movie.AverageRating = movie.Reviews.Average(r => r.Rating);
                movie.TotalReviews = movie.Reviews.Count;
                _dbSet.Update(movie);
            }
        }
        public async Task<Movie?> GetMovieIncludingDeletedAsync(int movieId)
        {
            return await _dbSet
                .IgnoreQueryFilters()  // Bỏ qua query filter (soft delete)
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .Include(m => m.MoviePersons)
                    .ThenInclude(mp => mp.Person)
                .Include(m => m.MovieImages)
                .Include(m => m.Reviews.Take(5))
                .FirstOrDefaultAsync(m => m.MovieId == movieId);
        }

        /// <summary>
        /// Đếm tổng số phim (không bao gồm đã xóa)
        /// </summary>
        public async Task<int> CountMoviesAsync()
        {
            return await _dbSet.CountAsync();
        }

        /// <summary>
        /// Đếm số phim theo trạng thái
        /// </summary>
        public async Task<int> CountMoviesByStatusAsync(string status)
        {
            return await _dbSet.CountAsync(m => m.Status == status);
        }

        /// <summary>
        /// Tính tổng lượt xem của tất cả phim
        /// </summary>
        public async Task<long> GetTotalViewsAsync()
        {
            return await _dbSet.SumAsync(m => (long)m.ViewCount);
        }

        /// <summary>
        /// Tính điểm đánh giá trung bình toàn hệ thống
        /// </summary>
        public async Task<double> GetAverageRatingOverallAsync()
        {
            var moviesWithReviews = await _dbSet
                .Where(m => m.TotalReviews > 0)
                .ToListAsync();

            if (!moviesWithReviews.Any())
                return 0;

            return Math.Round(moviesWithReviews.Average(m => m.AverageRating), 1);
        }

        /// <summary>
        /// Lấy danh sách phim phổ biến theo khoảng thời gian (dựa vào ViewCount)
        /// </summary>
        public async Task<IEnumerable<Movie>> GetPopularMoviesByDateRangeAsync(
            DateTime from,
            DateTime to,
            int limit)
        {
            return await _dbSet
                .Include(m => m.MovieGenres)
                    .ThenInclude(mg => mg.Genre)
                .Where(m => m.CreatedAt >= from && m.CreatedAt <= to)
                .OrderByDescending(m => m.ViewCount)
                .ThenByDescending(m => m.AverageRating)
                .Take(limit)
                .ToListAsync();
        }
    }
}