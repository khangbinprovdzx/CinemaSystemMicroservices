using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Movie;
using MovieService.DTOs.Review;
using MovieService.DTOs.Statistics;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StaffController : ControllerBase
    {
        private readonly IStatisticsService _statisticsService;
        private readonly IReviewService _reviewService;
        private readonly IMovieService _movieService;
        private readonly IMovieRepository _movieRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<StaffController> _logger;

        public StaffController(
            IStatisticsService statisticsService,
            IReviewService reviewService,
            IMovieService movieService,
            IMovieRepository movieRepository,
            IUnitOfWork unitOfWork,
            ILogger<StaffController> logger)
        {
            _statisticsService = statisticsService;
            _reviewService = reviewService;
            _movieService = movieService;
            _movieRepository = movieRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Helper method: Kiểm tra role Staff hoặc Admin
        /// </summary>
        private bool IsStaffOrAdmin()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            return role == "Staff" || role == "Admin";
        }

        /// <summary>
        /// 22. GET /api/staff/movies/statistics - Thống kê tổng quan về phim
        /// </summary>
        [HttpGet("movies/statistics")]
        public async Task<ActionResult<ApiResponseDto<MovieStatisticsDto>>> GetMovieStatistics()
        {
            try
            {
                // ✅ Kiểm tra role Staff hoặc Admin
                if (!IsStaffOrAdmin())
                {
                    var role = User.FindFirst(ClaimTypes.Role)?.Value;
                    _logger.LogWarning("User with role {Role} tried to access staff statistics", role);
                    return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieStatisticsDto>
                    {
                        Success = false,
                        Message = "Bạn không có quyền truy cập chức năng này",
                        Errors = new List<string> { "Only Staff or Admin can access this endpoint" }
                    });
                }

                var result = await _statisticsService.GetMovieStatisticsAsync();

                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetMovieStatistics");
                return StatusCode(500, new ApiResponseDto<MovieStatisticsDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 23. GET /api/staff/reviews/pending - Lấy danh sách review chờ xác minh
        /// </summary>
        [HttpGet("reviews/pending")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<ReviewDto>>>> GetPendingReviews(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                // ✅ Kiểm tra role Staff hoặc Admin
                if (!IsStaffOrAdmin())
                {
                    var role = User.FindFirst(ClaimTypes.Role)?.Value;
                    _logger.LogWarning("User with role {Role} tried to access pending reviews", role);
                    return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                    {
                        Success = false,
                        Message = "Bạn không có quyền truy cập chức năng này",
                        Errors = new List<string> { "Only Staff or Admin can access this endpoint" }
                    });
                }

                var result = await _reviewService.GetPendingReviewsAsync(pageNumber, pageSize);

                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPendingReviews");
                return StatusCode(500, new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 24. PUT /api/staff/reviews/{id}/verify - Xác minh review
        /// </summary>
        [HttpPut("reviews/{id}/verify")]
        public async Task<ActionResult<ApiResponseDto<ReviewDto>>> VerifyReview(
            int id,
            [FromBody] VerifyReviewDto verifyDto)
        {
            try
            {
                // ✅ Kiểm tra role Staff hoặc Admin
                if (!IsStaffOrAdmin())
                {
                    var role = User.FindFirst(ClaimTypes.Role)?.Value;
                    _logger.LogWarning("User with role {Role} tried to verify review {ReviewId}", role, id);
                    return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<ReviewDto>
                    {
                        Success = false,
                        Message = "Bạn không có quyền truy cập chức năng này",
                        Errors = new List<string> { "Only Staff or Admin can verify reviews" }
                    });
                }

                var result = await _reviewService.VerifyReviewAsync(id, verifyDto.IsVerified);

                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in VerifyReview for review {ReviewId}", id);
                return StatusCode(500, new ApiResponseDto<ReviewDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 25. PUT /api/staff/movies/{id}/status - Cập nhật trạng thái phim
        /// </summary>
        [HttpPut("movies/{id}/status")]
        public async Task<ActionResult<ApiResponseDto<MovieListDto>>> UpdateMovieStatus(
            int id,
            [FromBody] UpdateMovieStatusDto statusDto)
        {
            try
            {
                // ✅ Kiểm tra role Staff hoặc Admin
                if (!IsStaffOrAdmin())
                {
                    var role = User.FindFirst(ClaimTypes.Role)?.Value;
                    _logger.LogWarning("User with role {Role} tried to update movie {MovieId} status", role, id);
                    return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieListDto>
                    {
                        Success = false,
                        Message = "Bạn không có quyền truy cập chức năng này",
                        Errors = new List<string> { "Only Staff or Admin can update movie status" }
                    });
                }

                // Lấy movie
                var movie = await _movieRepository.GetByIdAsync(id);
                if (movie == null)
                {
                    return NotFound(new ApiResponseDto<MovieListDto>
                    {
                        Success = false,
                        Message = "Không tìm thấy phim"
                    });
                }

                // Cập nhật status
                movie.Status = statusDto.Status;
                movie.UpdatedAt = DateTime.UtcNow;

                _movieRepository.Update(movie);
                await _unitOfWork.SaveChangesAsync();

                // Map sang DTO
                var movieDto = new MovieListDto
                {
                    MovieId = movie.MovieId,
                    Title = movie.Title,
                    PosterUrl = movie.PosterUrl,
                    Duration = movie.Duration,
                    Language = movie.Language,
                    ReleaseDate = movie.ReleaseDate,
                    Status = movie.Status,
                    Rating = movie.Rating,
                    AverageRating = movie.AverageRating,
                    TotalReviews = movie.TotalReviews,
                    Genres = movie.MovieGenres?.Select(mg => mg.Genre.Name).ToList() ?? new List<string>()
                };

                return Ok(new ApiResponseDto<MovieListDto>
                {
                    Success = true,
                    Message = "Cập nhật trạng thái phim thành công",
                    Data = movieDto
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating movie status for movie {MovieId}", id);
                return StatusCode(500, new ApiResponseDto<MovieListDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 26. GET /api/staff/movies/popular - Lấy phim phổ biến theo khoảng thời gian
        /// </summary>
        [HttpGet("movies/popular")]
        public async Task<ActionResult<ApiResponseDto<List<MovieListDto>>>> GetPopularMovies(
            [FromQuery] DateTime from,
            [FromQuery] DateTime to,
            [FromQuery] int limit = 10)
        {
            try
            {
                // ✅ Kiểm tra role Staff hoặc Admin
                if (!IsStaffOrAdmin())
                {
                    var role = User.FindFirst(ClaimTypes.Role)?.Value;
                    _logger.LogWarning("User with role {Role} tried to access popular movies", role);
                    return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<List<MovieListDto>>
                    {
                        Success = false,
                        Message = "Bạn không có quyền truy cập chức năng này",
                        Errors = new List<string> { "Only Staff or Admin can access this endpoint" }
                    });
                }

                var movies = await _movieRepository.GetPopularMoviesByDateRangeAsync(from, to, limit);

                var movieDtos = movies.Select(m => new MovieListDto
                {
                    MovieId = m.MovieId,
                    Title = m.Title,
                    PosterUrl = m.PosterUrl,
                    Duration = m.Duration,
                    Language = m.Language,
                    ReleaseDate = m.ReleaseDate,
                    Status = m.Status,
                    Rating = m.Rating,
                    AverageRating = m.AverageRating,
                    TotalReviews = m.TotalReviews,
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                return Ok(new ApiResponseDto<List<MovieListDto>>
                {
                    Success = true,
                    Message = "Lấy danh sách phim phổ biến thành công",
                    Data = movieDtos
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting popular movies from {From} to {To}", from, to);
                return StatusCode(500, new ApiResponseDto<List<MovieListDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }
    }
}