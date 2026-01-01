using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.MovieGenre;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/admin/movies/{movieId}/genres")]
    public class AdminMovieGenreController : ControllerBase
    {
        private readonly IMovieGenreService _movieGenreService;
        private readonly ILogger<AdminMovieGenreController> _logger;

        public AdminMovieGenreController(
            IMovieGenreService movieGenreService,
            ILogger<AdminMovieGenreController> logger)
        {
            _movieGenreService = movieGenreService;
            _logger = logger;
        }

        /// <summary>
        /// API #40: Thêm thể loại cho phim
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="addDto">Danh sách GenreIds cần thêm</param>
        /// <returns>Kết quả thêm thể loại</returns>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AddGenresToMovie(
            int movieId,
            [FromBody] AddMovieGenreDto addDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to add genres to movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can add genres to movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} adding genres to movie: {MovieId}", userId, movieId);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _movieGenreService.AddGenresToMovieAsync(movieId, addDto);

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
        /// API #41: Xóa thể loại khỏi phim
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="genreId">ID của thể loại cần xóa</param>
        /// <returns>Kết quả xóa thể loại</returns>
        [HttpDelete("{genreId}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RemoveGenreFromMovie(int movieId, int genreId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to remove genre {GenreId} from movie {MovieId}", 
                    genreId, movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can remove genres from movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} removing genre {GenreId} from movie {MovieId}", 
                userId, genreId, movieId);

            var result = await _movieGenreService.RemoveGenreFromMovieAsync(movieId, genreId);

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
        /// Helper API: Lấy danh sách GenreIds của một phim (Optional - for debugging)
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <returns>Danh sách GenreIds</returns>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<List<int>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<List<int>>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetGenresByMovie(int movieId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get genres for movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<List<int>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access this endpoint" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting genres for movie: {MovieId}", userId, movieId);

            var result = await _movieGenreService.GetGenreIdsByMovieAsync(movieId);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
    }
}