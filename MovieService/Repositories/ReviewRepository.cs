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
    public class ReviewRepository : GenericRepository<Review>, IReviewRepository
    {
        public ReviewRepository(MovieDbContext context) : base(context) { }

        public async Task<(IEnumerable<Review> Reviews, int TotalCount)> GetReviewsAsync(
            int? movieId,
            int? userId,
            int? minRating,
            int? maxRating,
            bool? isVerified,
            string sortBy,
            string sortOrder,
            int pageNumber,
            int pageSize)
        {
            var query = _dbSet.AsQueryable();

            if (movieId.HasValue)
            {
                query = query.Where(r => r.MovieId == movieId.Value);
            }

            if (userId.HasValue)
            {
                query = query.Where(r => r.UserId == userId.Value);
            }

            if (minRating.HasValue)
            {
                query = query.Where(r => r.Rating >= minRating.Value);
            }

            if (maxRating.HasValue)
            {
                query = query.Where(r => r.Rating <= maxRating.Value);
            }

            if (isVerified.HasValue)
            {
                query = query.Where(r => r.IsVerified == isVerified.Value);
            }

            var totalCount = await query.CountAsync();

            query = sortBy.ToLower() switch
            {
                "rating" => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(r => r.Rating) 
                    : query.OrderByDescending(r => r.Rating),
                "helpfulcount" => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(r => r.HelpfulCount) 
                    : query.OrderByDescending(r => r.HelpfulCount),
                _ => sortOrder.ToLower() == "asc" 
                    ? query.OrderBy(r => r.CreatedAt) 
                    : query.OrderByDescending(r => r.CreatedAt)
            };

            var reviews = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (reviews, totalCount);
        }

        public async Task<Review?> GetReviewByUserAndMovieAsync(int userId, int movieId)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.UserId == userId && r.MovieId == movieId);
        }

        public async Task<IEnumerable<Review>> GetTopReviewsByMovieAsync(int movieId, int count)
        {
            return await _dbSet
                .Where(r => r.MovieId == movieId)
                .OrderByDescending(r => r.HelpfulCount)
                .ThenByDescending(r => r.CreatedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<IEnumerable<Review>> GetReviewsByUserAsync(int userId, int pageNumber, int pageSize)
        {
            return await _dbSet
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<Review>> GetPendingReviewsAsync(int pageNumber, int pageSize)
        {
            return await _dbSet
                .Where(r => !r.IsVerified)
                .OrderBy(r => r.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task IncrementHelpfulCountAsync(int reviewId)
        {
            var review = await _dbSet.FindAsync(reviewId);
            if (review != null)
            {
                review.HelpfulCount++;
                _dbSet.Update(review);
            }
        }
        /// <summary>
        /// Đếm tổng số review (không bao gồm đã xóa)
        /// </summary>
        public async Task<int> CountReviewsAsync()
        {
            return await _dbSet.CountAsync();
        }

        /// <summary>
        /// Đếm số review chờ xác minh
        /// </summary>
        public async Task<int> CountPendingReviewsAsync()
        {
            return await _dbSet.CountAsync(r => !r.IsVerified);
        }
    }
}