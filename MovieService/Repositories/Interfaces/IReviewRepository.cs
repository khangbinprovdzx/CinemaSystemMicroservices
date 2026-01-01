using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IReviewRepository : IGenericRepository<Review>
    {
        Task<(IEnumerable<Review> Reviews, int TotalCount)> GetReviewsAsync(
            int? movieId,
            int? userId,
            int? minRating,
            int? maxRating,
            bool? isVerified,
            string sortBy,
            string sortOrder,
            int pageNumber,
            int pageSize);
        Task<Review?> GetReviewByUserAndMovieAsync(int userId, int movieId);
        Task<IEnumerable<Review>> GetTopReviewsByMovieAsync(int movieId, int count);
        Task<IEnumerable<Review>> GetReviewsByUserAsync(int userId, int pageNumber, int pageSize);
        Task<IEnumerable<Review>> GetPendingReviewsAsync(int pageNumber, int pageSize);
        Task IncrementHelpfulCountAsync(int reviewId);
        Task<int> CountReviewsAsync();
        Task<int> CountPendingReviewsAsync();
    }
}