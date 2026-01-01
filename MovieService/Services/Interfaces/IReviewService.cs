using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.Review;

namespace MovieService.Services.Interfaces
{
    public interface IReviewService
    {
        // Customer APIs
        Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetReviewsByMovieAsync(int movieId, ReviewFilterDto filter);
        Task<ApiResponseDto<ReviewDto>> CreateReviewAsync(int userId, CreateReviewDto createDto);
        Task<ApiResponseDto<ReviewDto>> UpdateReviewAsync(int reviewId, int userId, UpdateReviewDto updateDto);
        Task<ApiResponseDto<bool>> DeleteReviewAsync(int reviewId, int userId);
        Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetMyReviewsAsync(int userId, int pageNumber, int pageSize);
        Task<ApiResponseDto<bool>> MarkReviewHelpfulAsync(int reviewId, int userId);
        
        // Staff APIs
        Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetPendingReviewsAsync(int pageNumber, int pageSize);
        Task<ApiResponseDto<ReviewDto>> VerifyReviewAsync(int reviewId, bool isVerified);
        
        // Admin APIs
        Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetAllReviewsAsync(ReviewFilterDto filter);
        Task<ApiResponseDto<bool>> DeleteReviewByAdminAsync(int reviewId);
    }
}