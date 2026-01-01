using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Review;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/admin/reviews")]
    public class AdminReviewsController : ControllerBase
    {
        private readonly IReviewService _reviewService;
        private readonly ILogger<AdminReviewsController> _logger;

        public AdminReviewsController(
            IReviewService reviewService,
            ILogger<AdminReviewsController> logger)
        {
            _reviewService = reviewService;
            _logger = logger;
        }

        /// <summary>
        /// API #48: Lấy tất cả review (có filter)
        /// </summary>
        /// <param name="filter">Filter parameters (MovieId, UserId, Rating, IsVerified, Pagination)</param>
        /// <returns>Danh sách reviews với phân trang</returns>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllReviews([FromQuery] ReviewFilterDto filter)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get all reviews");
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access all reviews" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting all reviews - Page: {Page}, Size: {Size}, MovieId: {MovieId}, UserId: {FilterUserId}", 
                userId, filter.PageNumber, filter.PageSize, filter.MovieId, filter.UserId);

            var result = await _reviewService.GetAllReviewsAsync(filter);

            return Ok(result);
        }

        /// <summary>
        /// API #49: Xóa review vi phạm
        /// </summary>
        /// <param name="id">ID của review cần xóa</param>
        /// <returns>Kết quả xóa</returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeleteReview(int id)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to delete review {ReviewId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can delete reviews" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} deleting review: {ReviewId}", userId, id);

            var result = await _reviewService.DeleteReviewByAdminAsync(id);

            if (!result.Success)
            {
                if (result.Message.Contains("not found"))
                {
                    return NotFound(result);
                }
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Lấy reviews chờ xác minh (for quick access)
        /// </summary>
        /// <param name="pageNumber">Số trang</param>
        /// <param name="pageSize">Số items mỗi trang</param>
        /// <returns>Danh sách reviews chờ xác minh</returns>
        [HttpGet("pending")]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPendingReviews(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get pending reviews");
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access pending reviews" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting pending reviews - Page: {Page}, Size: {Size}", 
                userId, pageNumber, pageSize);

            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var result = await _reviewService.GetPendingReviewsAsync(pageNumber, pageSize);

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Xác minh review (Admin cũng có thể dùng)
        /// </summary>
        /// <param name="id">ID của review</param>
        /// <param name="isVerified">True để xác minh, False để hủy xác minh</param>
        /// <returns>Review sau khi cập nhật</returns>
        [HttpPut("{id}/verify")]
        [ProducesResponseType(typeof(ApiResponseDto<ReviewDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<ReviewDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> VerifyReview(
            int id,
            [FromBody] bool isVerified)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to verify review {ReviewId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<ReviewDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can verify reviews" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} verifying review {ReviewId}: {IsVerified}", userId, id, isVerified);

            var result = await _reviewService.VerifyReviewAsync(id, isVerified);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Lấy reviews theo MovieId (for debugging)
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="pageNumber">Số trang</param>
        /// <param name="pageSize">Số items mỗi trang</param>
        /// <returns>Danh sách reviews của phim</returns>
        [HttpGet("movie/{movieId}")]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<ReviewDto>>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetReviewsByMovie(
            int movieId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get reviews for movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access this endpoint" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting reviews for movie {MovieId}", userId, movieId);

            var filter = new ReviewFilterDto
            {
                MovieId = movieId,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            var result = await _reviewService.GetReviewsByMovieAsync(movieId, filter);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Lấy reviews theo UserId (for debugging)
        /// </summary>
        /// <param name="userId">ID của user</param>
        /// <param name="pageNumber">Số trang</param>
        /// <param name="pageSize">Số items mỗi trang</param>
        /// <returns>Danh sách reviews của user</returns>
        [HttpGet("user/{userId}")]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<ReviewDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetReviewsByUser(
            int userId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get reviews for user {UserId}", userId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PaginatedResultDto<ReviewDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access this endpoint" }
                });
            }

            var adminUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {AdminUserId} getting reviews for user {UserId}", adminUserId, userId);

            var filter = new ReviewFilterDto
            {
                UserId = userId,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            var result = await _reviewService.GetAllReviewsAsync(filter);

            return Ok(result);
        }
    }
}