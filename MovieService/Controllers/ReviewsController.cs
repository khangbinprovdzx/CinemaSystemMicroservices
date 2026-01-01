using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Review;
using MovieService.Services.Interfaces;

namespace MovieService.Controllers
{
    [Route("api")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _reviewService;
        private readonly ILogger<ReviewsController> _logger;

        public ReviewsController(IReviewService reviewService, ILogger<ReviewsController> logger)
        {
            _reviewService = reviewService;
            _logger = logger;
        }

        /// <summary>
        /// 12. GET /api/movies/{movieId}/reviews - Lấy danh sách review của 1 phim
        /// </summary>
        [HttpGet("movies/{movieId}/reviews")]
        public async Task<IActionResult> GetReviewsByMovie(
            int movieId,
            [FromQuery] ReviewFilterDto filter)
        {
            var result = await _reviewService.GetReviewsByMovieAsync(movieId, filter);
            
            if (!result.Success)
                return NotFound(result);
            
            return Ok(result);
        }

        /// <summary>
        /// 13. POST /api/reviews - Tạo review mới (Customer đã đăng nhập)
        /// </summary>
        [HttpPost("reviews")]
        public async Task<IActionResult> CreateReview([FromBody] CreateReviewDto createDto)
        {
            // ✅ Kiểm tra authentication
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                _logger.LogWarning("Unauthenticated user tried to create review");
                return Unauthorized(new { success = false, message = "Bạn cần đăng nhập để tạo review" });
            }

            // ✅ Kiểm tra role Customer
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                _logger.LogWarning("User {UserId} with role {Role} tried to create review", userId, role);
                return StatusCode(StatusCodes.Status403Forbidden, new 
                { 
                    success = false, 
                    message = "Chỉ Customer mới có thể tạo review" 
                });
            }

            var result = await _reviewService.CreateReviewAsync(userId, createDto);
            
            if (!result.Success)
                return BadRequest(result);
            
            return CreatedAtAction(nameof(GetReviewsByMovie), new { movieId = createDto.MovieId }, result);
        }

        /// <summary>
        /// 14. PUT /api/reviews/{id} - Sửa review của mình
        /// </summary>
        [HttpPut("reviews/{id}")]
        public async Task<IActionResult> UpdateReview(int id, [FromBody] UpdateReviewDto updateDto)
        {
            // ✅ Kiểm tra authentication
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                _logger.LogWarning("Unauthenticated user tried to update review {ReviewId}", id);
                return Unauthorized(new { success = false, message = "Bạn cần đăng nhập để sửa review" });
            }

            // ✅ Kiểm tra role Customer
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                _logger.LogWarning("User {UserId} with role {Role} tried to update review {ReviewId}", 
                    userId, role, id);
                return StatusCode(StatusCodes.Status403Forbidden, new 
                { 
                    success = false, 
                    message = "Chỉ Customer mới có thể sửa review" 
                });
            }

            var result = await _reviewService.UpdateReviewAsync(id, userId, updateDto);
            
            if (!result.Success)
                return BadRequest(result);
            
            return Ok(result);
        }

        /// <summary>
        /// 15. DELETE /api/reviews/{id} - Xóa review của mình
        /// </summary>
        [HttpDelete("reviews/{id}")]
        public async Task<IActionResult> DeleteReview(int id)
        {
            // ✅ Kiểm tra authentication
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                _logger.LogWarning("Unauthenticated user tried to delete review {ReviewId}", id);
                return Unauthorized(new { success = false, message = "Bạn cần đăng nhập để xóa review" });
            }

            // ✅ Kiểm tra role Customer
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                _logger.LogWarning("User {UserId} with role {Role} tried to delete review {ReviewId}", 
                    userId, role, id);
                return StatusCode(StatusCodes.Status403Forbidden, new 
                { 
                    success = false, 
                    message = "Chỉ Customer mới có thể xóa review" 
                });
            }

            var result = await _reviewService.DeleteReviewAsync(id, userId);
            
            if (!result.Success)
                return BadRequest(result);
            
            return Ok(result);
        }

        /// <summary>
        /// 16. GET /api/reviews/my-reviews - Lấy tất cả review của user hiện tại
        /// </summary>
        [HttpGet("reviews/my-reviews")]
        public async Task<IActionResult> GetMyReviews(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            // ✅ Kiểm tra authentication
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                _logger.LogWarning("Unauthenticated user tried to get my reviews");
                return Unauthorized(new { success = false, message = "Bạn cần đăng nhập để xem review của mình" });
            }

            // ✅ Kiểm tra role Customer
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                _logger.LogWarning("User {UserId} with role {Role} tried to get my reviews", userId, role);
                return StatusCode(StatusCodes.Status403Forbidden, new 
                { 
                    success = false, 
                    message = "Chỉ Customer mới có thể xem review của mình" 
                });
            }

            var result = await _reviewService.GetMyReviewsAsync(userId, pageNumber, pageSize);
            
            return Ok(result);
        }

        /// <summary>
        /// 17. POST /api/reviews/{id}/helpful - Đánh dấu review hữu ích
        /// </summary>
        [HttpPost("reviews/{id}/helpful")]
        public async Task<IActionResult> MarkReviewHelpful(int id)
        {
            // ✅ Kiểm tra authentication
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                _logger.LogWarning("Unauthenticated user tried to mark review {ReviewId} helpful", id);
                return Unauthorized(new { success = false, message = "Bạn cần đăng nhập để đánh dấu review hữu ích" });
            }

            // ✅ Kiểm tra role Customer
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Customer")
            {
                _logger.LogWarning("User {UserId} with role {Role} tried to mark review {ReviewId} helpful", 
                    userId, role, id);
                return StatusCode(StatusCodes.Status403Forbidden, new 
                { 
                    success = false, 
                    message = "Chỉ Customer mới có thể đánh dấu review hữu ích" 
                });
            }

            var result = await _reviewService.MarkReviewHelpfulAsync(id, userId);
            
            if (!result.Success)
                return BadRequest(result);
            
            return Ok(result);
        }
    }
}