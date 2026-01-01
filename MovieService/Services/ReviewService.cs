using MovieService.DTOs.Common;
using MovieService.DTOs.Review;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;

namespace MovieService.Services
{
    public class ReviewService : IReviewService
    {
        private readonly IReviewRepository _reviewRepository;
        private readonly IMovieRepository _movieRepository;
        private readonly IUserServiceClient _userServiceClient;
        private readonly ILogger<ReviewService> _logger;
        private readonly IUnitOfWork _unitOfWork;

        public ReviewService(
            IUnitOfWork unitOfWork,
            IReviewRepository reviewRepository,
            IMovieRepository movieRepository,
            IUserServiceClient userServiceClient,
            ILogger<ReviewService> logger)
        {
            _unitOfWork = unitOfWork;
            _reviewRepository = reviewRepository;
            _movieRepository = movieRepository;
            _userServiceClient = userServiceClient;
            _logger = logger;
        }

        #region Customer APIs

        /// <summary>
        /// 12. GET /api/movies/{movieId}/reviews - Lấy danh sách review của 1 phim
        /// </summary>
        public async Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetReviewsByMovieAsync(
            int movieId,
            ReviewFilterDto filter)
        {
            try
            {
                // Kiểm tra phim có tồn tại không
                var movie = await _movieRepository.GetByIdAsync(movieId);
                if (movie == null)
                {
                    return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                    {
                        Success = false,
                        Message = "Không tìm thấy phim",
                        Data = null
                    };
                }

                // Set movieId vào filter
                filter.MovieId = movieId;

                // Lấy reviews từ repository
                var (reviews, totalCount) = await _reviewRepository.GetReviewsAsync(
                    filter.MovieId,
                    filter.UserId,
                    filter.MinRating,
                    filter.MaxRating,
                    filter.IsVerified,
                    filter.SortBy,
                    filter.SortOrder,
                    filter.PageNumber,
                    filter.PageSize
                );

                if (!reviews.Any())
                {
                    return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                    {
                        Success = true,
                        Message = "Chưa có review nào cho phim này",
                        Data = new PaginatedResultDto<ReviewDto>
                        {
                            Items = new List<ReviewDto>(),
                            TotalCount = 0,
                            PageNumber = filter.PageNumber,
                            PageSize = filter.PageSize
                        }
                    };
                }

                // Lấy thông tin user từ UserService qua RabbitMQ
                var userIds = reviews.Select(r => r.UserId).Distinct().ToList();
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(userIds);

                // Map sang DTO
                var reviewDtos = reviews.Select(r => new ReviewDto
                {
                    ReviewId = r.ReviewId,
                    MovieId = r.MovieId,
                    UserId = r.UserId,
                    UserName = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].FullName
                        : "Unknown User",
                    UserAvatar = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].Avatar
                        : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    IsVerified = r.IsVerified,
                    HelpfulCount = r.HelpfulCount,
                    IsHelpfulByCurrentUser = false // TODO: Implement sau
                }).ToList();

                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = true,
                    Message = "Lấy danh sách review thành công",
                    Data = new PaginatedResultDto<ReviewDto>
                    {
                        Items = reviewDtos,
                        TotalCount = totalCount,
                        PageNumber = filter.PageNumber,
                        PageSize = filter.PageSize
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reviews for movie {MovieId}", movieId);
                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy danh sách review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 13. POST /api/reviews - Tạo review mới
        /// </summary>
        public async Task<ApiResponseDto<ReviewDto>> CreateReviewAsync(int userId, CreateReviewDto createDto)
        {
            try
            {
                // Kiểm tra phim có tồn tại không
                var movie = await _movieRepository.GetByIdAsync(createDto.MovieId);
                if (movie == null)
                {
                    return new ApiResponseDto<ReviewDto>
                    {
                        Success = false,
                        Message = "Không tìm thấy phim"
                    };
                }

                // Kiểm tra user đã review phim này chưa
                var existingReview = await _reviewRepository.GetReviewByUserAndMovieAsync(userId, createDto.MovieId);
                if (existingReview != null)
                {
                    return new ApiResponseDto<ReviewDto>
                    {
                        Success = false,
                        Message = "Bạn đã đánh giá phim này rồi"
                    };
                }

                // Tạo review mới
                var review = new Review
                {
                    MovieId = createDto.MovieId,
                    UserId = userId,
                    Rating = createDto.Rating,
                    Comment = createDto.Comment,
                    CreatedAt = DateTime.UtcNow,
                    IsVerified = false,
                    HelpfulCount = 0
                };

                await _reviewRepository.AddAsync(review);
                await _unitOfWork.SaveChangesAsync();

                // Cập nhật AverageRating và TotalReviews của Movie
                await UpdateMovieRatingAsync(createDto.MovieId);

                // Lấy thông tin user từ UserService
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(new List<int> { userId });
                var userInfo = usersInfo.ContainsKey(userId)
                    ? usersInfo[userId]
                    : new DTOs.RabbitMQ.UserInfoResponseDto { UserId = userId, FullName = "Unknown User" };

                var reviewDto = new ReviewDto
                {
                    ReviewId = review.ReviewId,
                    MovieId = review.MovieId,
                    UserId = review.UserId,
                    UserName = userInfo.FullName,
                    UserAvatar = userInfo.Avatar,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    CreatedAt = review.CreatedAt,
                    UpdatedAt = review.UpdatedAt,
                    IsVerified = review.IsVerified,
                    HelpfulCount = review.HelpfulCount
                };

                return new ApiResponseDto<ReviewDto>
                {
                    Success = true,
                    Message = "Tạo review thành công",
                    Data = reviewDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating review for movie {MovieId} by user {UserId}",
                    createDto.MovieId, userId);
                return new ApiResponseDto<ReviewDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi tạo review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 14. PUT /api/reviews/{id} - Sửa review
        /// </summary>
        public async Task<ApiResponseDto<ReviewDto>> UpdateReviewAsync(
            int reviewId,
            int userId,
            UpdateReviewDto updateDto)
        {
            try
            {
                var review = await _reviewRepository.GetByIdAsync(reviewId);
                if (review == null)
                {
                    return new ApiResponseDto<ReviewDto>
                    {
                        Success = false,
                        Message = "Không tìm thấy review"
                    };
                }

                // Kiểm tra quyền sở hữu
                if (review.UserId != userId)
                {
                    return new ApiResponseDto<ReviewDto>
                    {
                        Success = false,
                        Message = "Bạn không có quyền sửa review này"
                    };
                }

                // Cập nhật
                review.Rating = updateDto.Rating;
                review.Comment = updateDto.Comment;
                review.UpdatedAt = DateTime.UtcNow;

                _reviewRepository.Update(review);
                await _unitOfWork.SaveChangesAsync();

                // Cập nhật lại rating của movie
                await UpdateMovieRatingAsync(review.MovieId);

                // Lấy thông tin user
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(new List<int> { userId });
                var userInfo = usersInfo.ContainsKey(userId)
                    ? usersInfo[userId]
                    : new DTOs.RabbitMQ.UserInfoResponseDto { UserId = userId, FullName = "Unknown User" };

                var reviewDto = new ReviewDto
                {
                    ReviewId = review.ReviewId,
                    MovieId = review.MovieId,
                    UserId = review.UserId,
                    UserName = userInfo.FullName,
                    UserAvatar = userInfo.Avatar,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    CreatedAt = review.CreatedAt,
                    UpdatedAt = review.UpdatedAt,
                    IsVerified = review.IsVerified,
                    HelpfulCount = review.HelpfulCount
                };

                return new ApiResponseDto<ReviewDto>
                {
                    Success = true,
                    Message = "Cập nhật review thành công",
                    Data = reviewDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating review {ReviewId}", reviewId);
                return new ApiResponseDto<ReviewDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 15. DELETE /api/reviews/{id} - Xóa review
        /// </summary>
        public async Task<ApiResponseDto<bool>> DeleteReviewAsync(int reviewId, int userId)
        {
            try
            {
                var review = await _reviewRepository.GetByIdAsync(reviewId);
                if (review == null)
                {
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không tìm thấy review"
                    };
                }

                // Kiểm tra quyền sở hữu
                if (review.UserId != userId)
                {
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Bạn không có quyền xóa review này"
                    };
                }

                var movieId = review.MovieId;

                // Soft delete
                review.IsDeleted = true;
                _reviewRepository.Update(review);
                await _unitOfWork.SaveChangesAsync();

                // Cập nhật lại rating của movie
                await UpdateMovieRatingAsync(movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Xóa review thành công",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting review {ReviewId}", reviewId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xóa review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 16. GET /api/reviews/my-reviews - Lấy reviews của user hiện tại
        /// </summary>
        public async Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetMyReviewsAsync(
            int userId,
            int pageNumber,
            int pageSize)
        {
            try
            {
                var reviews = await _reviewRepository.GetReviewsByUserAsync(userId, pageNumber, pageSize);
                var totalCount = reviews.Count();

                if (!reviews.Any())
                {
                    return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                    {
                        Success = true,
                        Message = "Bạn chưa có review nào",
                        Data = new PaginatedResultDto<ReviewDto>
                        {
                            Items = new List<ReviewDto>(),
                            TotalCount = 0,
                            PageNumber = pageNumber,
                            PageSize = pageSize
                        }
                    };
                }

                // Lấy thông tin user
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(new List<int> { userId });
                var userInfo = usersInfo.ContainsKey(userId)
                    ? usersInfo[userId]
                    : new DTOs.RabbitMQ.UserInfoResponseDto { UserId = userId, FullName = "Unknown User" };

                var reviewDtos = reviews.Select(r => new ReviewDto
                {
                    ReviewId = r.ReviewId,
                    MovieId = r.MovieId,
                    UserId = r.UserId,
                    UserName = userInfo.FullName,
                    UserAvatar = userInfo.Avatar,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    IsVerified = r.IsVerified,
                    HelpfulCount = r.HelpfulCount
                }).ToList();

                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = true,
                    Message = "Lấy danh sách review thành công",
                    Data = new PaginatedResultDto<ReviewDto>
                    {
                        Items = reviewDtos,
                        TotalCount = totalCount,
                        PageNumber = pageNumber,
                        PageSize = pageSize
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reviews for user {UserId}", userId);
                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy danh sách review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 17. POST /api/reviews/{id}/helpful - Đánh dấu review hữu ích
        /// </summary>
        public async Task<ApiResponseDto<bool>> MarkReviewHelpfulAsync(int reviewId, int userId)
        {
            try
            {
                var review = await _reviewRepository.GetByIdAsync(reviewId);
                if (review == null)
                {
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không tìm thấy review"
                    };
                }

                // TODO: Kiểm tra user đã đánh dấu helpful chưa (cần thêm bảng ReviewHelpful)
                // Tạm thời chỉ tăng count
                await _reviewRepository.IncrementHelpfulCountAsync(reviewId);
                await _unitOfWork.SaveChangesAsync();

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Đã đánh dấu review hữu ích",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking review {ReviewId} as helpful", reviewId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion

        #region Staff APIs (TODO)

        /// <summary>
        /// 23. GET /api/staff/reviews/pending - Lấy danh sách review chờ xác minh
        /// </summary>
        public async Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetPendingReviewsAsync(
            int pageNumber,
            int pageSize)
        {
            try
            {
                var reviews = await _reviewRepository.GetPendingReviewsAsync(pageNumber, pageSize);
                var totalCount = await _reviewRepository.CountPendingReviewsAsync();

                if (!reviews.Any())
                {
                    return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                    {
                        Success = true,
                        Message = "Không có review nào chờ xác minh",
                        Data = new PaginatedResultDto<ReviewDto>
                        {
                            Items = new List<ReviewDto>(),
                            TotalCount = 0,
                            PageNumber = pageNumber,
                            PageSize = pageSize
                        }
                    };
                }

                // Lấy thông tin user từ UserService
                var userIds = reviews.Select(r => r.UserId).Distinct().ToList();
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(userIds);

                var reviewDtos = reviews.Select(r => new ReviewDto
                {
                    ReviewId = r.ReviewId,
                    MovieId = r.MovieId,
                    UserId = r.UserId,
                    UserName = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].FullName
                        : "Unknown User",
                    UserAvatar = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].Avatar
                        : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    IsVerified = r.IsVerified,
                    HelpfulCount = r.HelpfulCount
                }).ToList();

                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = true,
                    Message = "Lấy danh sách review chờ xác minh thành công",
                    Data = new PaginatedResultDto<ReviewDto>
                    {
                        Items = reviewDtos,
                        TotalCount = totalCount,
                        PageNumber = pageNumber,
                        PageSize = pageSize
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending reviews");
                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy danh sách review chờ xác minh",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 24. PUT /api/staff/reviews/{id}/verify - Xác minh review
        /// </summary>
        public async Task<ApiResponseDto<ReviewDto>> VerifyReviewAsync(int reviewId, bool isVerified)
        {
            try
            {
                var review = await _reviewRepository.GetByIdAsync(reviewId);
                if (review == null)
                {
                    return new ApiResponseDto<ReviewDto>
                    {
                        Success = false,
                        Message = "Không tìm thấy review"
                    };
                }

                // Cập nhật trạng thái xác minh
                review.IsVerified = isVerified;
                review.UpdatedAt = DateTime.UtcNow;

                _reviewRepository.Update(review);
                await _unitOfWork.SaveChangesAsync();

                // Lấy thông tin user
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(new List<int> { review.UserId });
                var userInfo = usersInfo.ContainsKey(review.UserId)
                    ? usersInfo[review.UserId]
                    : new DTOs.RabbitMQ.UserInfoResponseDto { UserId = review.UserId, FullName = "Unknown User" };

                var reviewDto = new ReviewDto
                {
                    ReviewId = review.ReviewId,
                    MovieId = review.MovieId,
                    UserId = review.UserId,
                    UserName = userInfo.FullName,
                    UserAvatar = userInfo.Avatar,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    CreatedAt = review.CreatedAt,
                    UpdatedAt = review.UpdatedAt,
                    IsVerified = review.IsVerified,
                    HelpfulCount = review.HelpfulCount
                };

                return new ApiResponseDto<ReviewDto>
                {
                    Success = true,
                    Message = $"Review đã được {(isVerified ? "xác minh" : "hủy xác minh")}",
                    Data = reviewDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying review {ReviewId}", reviewId);
                return new ApiResponseDto<ReviewDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xác minh review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion

        #region Admin APIs (TODO)

        /// <summary>
        /// API #48: GET /api/admin/reviews - Lấy tất cả review (có filter)
        /// </summary>
        public async Task<ApiResponseDto<PaginatedResultDto<ReviewDto>>> GetAllReviewsAsync(ReviewFilterDto filter)
        {
            try
            {
                _logger.LogInformation("Admin getting all reviews with filter");

                // Validate pagination parameters
                if (filter.PageNumber < 1) filter.PageNumber = 1;
                if (filter.PageSize < 1 || filter.PageSize > 100) filter.PageSize = 20;

                // Lấy reviews từ repository
                var (reviews, totalCount) = await _reviewRepository.GetReviewsAsync(
                    filter.MovieId,
                    filter.UserId,
                    filter.MinRating,
                    filter.MaxRating,
                    filter.IsVerified,
                    filter.SortBy,
                    filter.SortOrder,
                    filter.PageNumber,
                    filter.PageSize
                );

                if (!reviews.Any())
                {
                    return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                    {
                        Success = true,
                        Message = "No reviews found",
                        Data = new PaginatedResultDto<ReviewDto>
                        {
                            Items = new List<ReviewDto>(),
                            TotalCount = 0,
                            PageNumber = filter.PageNumber,
                            PageSize = filter.PageSize
                        }
                    };
                }

                // Lấy thông tin user từ UserService qua RabbitMQ
                var userIds = reviews.Select(r => r.UserId).Distinct().ToList();
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(userIds);

                // Map sang DTO
                var reviewDtos = reviews.Select(r => new ReviewDto
                {
                    ReviewId = r.ReviewId,
                    MovieId = r.MovieId,
                    UserId = r.UserId,
                    UserName = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].FullName
                        : "Unknown User",
                    UserAvatar = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].Avatar
                        : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    IsVerified = r.IsVerified,
                    HelpfulCount = r.HelpfulCount,
                    IsHelpfulByCurrentUser = false
                }).ToList();

                _logger.LogInformation("Retrieved {Count} reviews out of {Total}", reviewDtos.Count, totalCount);

                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = true,
                    Message = "Reviews retrieved successfully",
                    Data = new PaginatedResultDto<ReviewDto>
                    {
                        Items = reviewDtos,
                        TotalCount = totalCount,
                        PageNumber = filter.PageNumber,
                        PageSize = filter.PageSize
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all reviews for admin");
                return new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving reviews",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #49: DELETE /api/admin/reviews/{id} - Xóa review vi phạm
        /// </summary>
        public async Task<ApiResponseDto<bool>> DeleteReviewByAdminAsync(int reviewId)
        {
            try
            {
                _logger.LogInformation("Admin deleting review: {ReviewId}", reviewId);

                var review = await _reviewRepository.GetByIdAsync(reviewId);
                if (review == null)
                {
                    _logger.LogWarning("Review not found: {ReviewId}", reviewId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Review not found",
                        Errors = new List<string> { $"Review with ID {reviewId} does not exist" }
                    };
                }

                if (review.IsDeleted)
                {
                    _logger.LogWarning("Review already deleted: {ReviewId}", reviewId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Review is already deleted",
                        Errors = new List<string> { "This review has already been deleted" }
                    };
                }

                var movieId = review.MovieId;

                // Soft delete review
                review.IsDeleted = true;
                _reviewRepository.Update(review);
                await _unitOfWork.SaveChangesAsync();

                // Cập nhật lại rating của movie
                await UpdateMovieRatingAsync(movieId);

                _logger.LogInformation("Admin successfully deleted review: {ReviewId}", reviewId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Review deleted successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting review {ReviewId} by admin", reviewId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while deleting review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Cập nhật AverageRating và TotalReviews của Movie
        /// </summary>
        private async Task UpdateMovieRatingAsync(int movieId)
        {
            try
            {
                var movie = await _movieRepository.GetByIdAsync(movieId);
                if (movie == null)
                {
                    _logger.LogWarning("MovieId {MovieId} not found when updating rating", movieId);
                    return;
                }

                // Lấy tất cả review hợp lệ (chưa xóa)
                var (reviews, _) = await _reviewRepository.GetReviewsAsync(
                    movieId: movieId,
                    userId: null,
                    minRating: null,
                    maxRating: null,
                    isVerified: null,
                    sortBy: "CreatedAt",
                    sortOrder: "desc",
                    pageNumber: 1,
                    pageSize: int.MaxValue
                );

                var validReviews = reviews.Where(r => !r.IsDeleted).ToList();

                if (validReviews.Count == 0)
                {
                    movie.AverageRating = 0;
                    movie.TotalReviews = 0;
                }
                else
                {
                    movie.TotalReviews = validReviews.Count;
                    movie.AverageRating = Math.Round(validReviews.Average(r => r.Rating), 1); // Làm tròn 1 chữ số
                }

                _movieRepository.Update(movie);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("🎬 Updated rating for MovieId {MovieId}: Avg={AverageRating}, Total={TotalReviews}",
                    movieId, movie.AverageRating, movie.TotalReviews);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating movie rating for MovieId {MovieId}", movieId);
            }
        }
        #endregion
    } 
}