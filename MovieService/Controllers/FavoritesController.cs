using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Favorite;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize] // Tất cả endpoint đều cần authentication
    public class FavoritesController : ControllerBase
    {
        private readonly IFavoriteService _favoriteService;
        private readonly ILogger<FavoritesController> _logger;

        public FavoritesController(
            IFavoriteService favoriteService,
            ILogger<FavoritesController> logger)
        {
            _favoriteService = favoriteService;
            _logger = logger;
        }

        /// <summary>
        /// 18. GET /api/favorites - Lấy danh sách phim yêu thích của user hiện tại
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<FavoriteDto>>>> GetMyFavorites(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                // Lấy userId từ JWT token
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new ApiResponseDto<PaginatedResultDto<FavoriteDto>>
                    {
                        Success = false,
                        Message = "Không tìm thấy thông tin user"
                    });
                }

                var result = await _favoriteService.GetFavoritesByUserAsync(userId, pageNumber, pageSize);
                
                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetMyFavorites");
                return StatusCode(500, new ApiResponseDto<PaginatedResultDto<FavoriteDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 19. POST /api/favorites - Thêm phim vào danh sách yêu thích
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<FavoriteDto>>> AddFavorite(
            [FromBody] AddFavoriteDto addDto)
        {
            try
            {
                // Lấy userId từ JWT token
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new ApiResponseDto<FavoriteDto>
                    {
                        Success = false,
                        Message = "Không tìm thấy thông tin user"
                    });
                }

                var result = await _favoriteService.AddFavoriteAsync(userId, addDto);
                
                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AddFavorite");
                return StatusCode(500, new ApiResponseDto<FavoriteDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 20. DELETE /api/favorites/{movieId} - Xóa phim khỏi danh sách yêu thích
        /// </summary>
        [HttpDelete("{movieId}")]
        public async Task<ActionResult<ApiResponseDto<bool>>> RemoveFavorite(int movieId)
        {
            try
            {
                // Lấy userId từ JWT token
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không tìm thấy thông tin user"
                    });
                }

                var result = await _favoriteService.RemoveFavoriteAsync(userId, movieId);
                
                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in RemoveFavorite for movie {MovieId}", movieId);
                return StatusCode(500, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// 21. GET /api/favorites/check/{movieId} - Kiểm tra phim có trong yêu thích không
        /// </summary>
        [HttpGet("check/{movieId}")]
        public async Task<ActionResult<ApiResponseDto<bool>>> CheckFavorite(int movieId)
        {
            try
            {
                // Lấy userId từ JWT token
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không tìm thấy thông tin user"
                    });
                }

                var result = await _favoriteService.CheckFavoriteAsync(userId, movieId);
                
                if (!result.Success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CheckFavorite for movie {MovieId}", movieId);
                return StatusCode(500, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trên server",
                    Errors = new List<string> { ex.Message }
                });
            }
        }
    }
}