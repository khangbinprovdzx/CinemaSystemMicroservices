using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Movie;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/admin/movies")]
    public class AdminMoviesController : ControllerBase
    {
        private readonly IMovieService _movieService;
        private readonly ILogger<AdminMoviesController> _logger;

        public AdminMoviesController(
            IMovieService movieService,
            ILogger<AdminMoviesController> logger)
        {
            _movieService = movieService;
            _logger = logger;
        }

        /// <summary>
        /// API #27: Tạo phim mới
        /// </summary>
        /// <param name="createDto">Thông tin phim cần tạo</param>
        /// <returns>Chi tiết phim vừa tạo</returns>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateMovie([FromBody] CreateMovieDto createDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to create movie");
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can create movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} creating new movie: {Title}", userId, createDto.Title);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _movieService.CreateMovieAsync(createDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return CreatedAtAction(
                nameof(MoviesController.GetMovieById),
                "Movies",
                new { id = result.Data!.MovieId },
                result
            );
        }

        /// <summary>
        /// API #28: Cập nhật thông tin phim
        /// </summary>
        /// <param name="id">ID của phim</param>
        /// <param name="updateDto">Thông tin cập nhật</param>
        /// <returns>Chi tiết phim sau khi cập nhật</returns>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateMovie(int id, [FromBody] UpdateMovieDto updateDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to update movie {MovieId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can update movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} updating movie: {MovieId}", userId, id);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _movieService.UpdateMovieAsync(id, updateDto);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #29: Xóa phim (soft delete)
        /// </summary>
        /// <param name="id">ID của phim</param>
        /// <returns>Kết quả xóa</returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteMovie(int id)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to delete movie {MovieId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can delete movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} soft deleting movie: {MovieId}", userId, id);

            var result = await _movieService.DeleteMovieAsync(id);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #30: Khôi phục phim đã xóa
        /// </summary>
        /// <param name="id">ID của phim</param>
        /// <returns>Chi tiết phim sau khi khôi phục</returns>
        [HttpPost("{id}/restore")]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieDetailDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RestoreMovie(int id)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to restore movie {MovieId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can restore movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} restoring movie: {MovieId}", userId, id);

            var result = await _movieService.RestoreMovieAsync(id);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #31: Xóa vĩnh viễn phim
        /// </summary>
        /// <param name="id">ID của phim</param>
        /// <returns>Kết quả xóa vĩnh viễn</returns>
        [HttpDelete("{id}/permanent")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> PermanentDeleteMovie(int id)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to permanently delete movie {MovieId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can permanently delete movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} permanently deleting movie: {MovieId}", userId, id);

            var result = await _movieService.PermanentDeleteMovieAsync(id);

            if (!result.Success)
            {
                if (result.Message.Contains("soft deleted"))
                {
                    return BadRequest(result);
                }
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #32: Lấy danh sách phim đã xóa
        /// </summary>
        /// <param name="pageNumber">Số trang (mặc định: 1)</param>
        /// <param name="pageSize">Số phim mỗi trang (mặc định: 20)</param>
        /// <returns>Danh sách phim đã xóa với phân trang</returns>
        [HttpGet("deleted")]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<MovieListDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDeletedMovies(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get deleted movies");
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access deleted movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting deleted movies - Page: {Page}, Size: {Size}", 
                userId, pageNumber, pageSize);

            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var result = await _movieService.GetDeletedMoviesAsync(pageNumber, pageSize);

            return Ok(result);
        }
    }
}