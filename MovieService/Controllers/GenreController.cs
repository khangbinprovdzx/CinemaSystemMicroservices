using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Genre;
using MovieService.DTOs.Movie;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api")]
    public class GenreController : ControllerBase
    {
        private readonly IGenreService _genreService;
        private readonly ILogger<GenreController> _logger;

        public GenreController(
            IGenreService genreService,
            ILogger<GenreController> logger)
        {
            _genreService = genreService;
            _logger = logger;
        }

        /// <summary>
        /// Tạo thể loại mới (Admin only)
        /// </summary>
        [HttpPost("admin/genres")]
        public async Task<ActionResult<ApiResponseDto<GenreDto>>> CreateGenre([FromBody] CreateGenreDto createDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                return Forbid(); // Trả về 403
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} creating genre: {Name}", userId, createDto.Name);

            var result = await _genreService.CreateGenreAsync(createDto);

            if (!result.Success)
            {
                _logger.LogWarning("Genre creation failed: {Message}", result.Message);
                return BadRequest(result);
            }

            return CreatedAtAction(
                nameof(GetGenreById), 
                new { genreId = result.Data!.GenreId }, 
                result);
        }

        /// <summary>
        /// Lấy tất cả thể loại (Public)
        /// </summary>
        [HttpGet("genres")]
        public async Task<ActionResult<ApiResponseDto<List<GenreDto>>>> GetAllGenres()
        {
            var result = await _genreService.GetAllGenresAsync();
            
            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Lấy chi tiết thể loại theo ID (Public)
        /// </summary>
        [HttpGet("genres/{genreId}")]
        public async Task<ActionResult<ApiResponseDto<GenreDto>>> GetGenreById(int genreId)
        {
            var result = await _genreService.GetGenreByIdAsync(genreId);
            
            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách phim theo thể loại (Public)
        /// </summary>
        [HttpGet("genres/{genreId}/movies")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<MovieListDto>>>> GetMoviesByGenre(
            int genreId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _genreService.GetMoviesByGenreAsync(genreId, pageNumber, pageSize);
            
            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Cập nhật thể loại (Admin only)
        /// </summary>
        [HttpPut("admin/genres/{genreId}")]
        public async Task<ActionResult<ApiResponseDto<GenreDto>>> UpdateGenre(
            int genreId, 
            [FromBody] UpdateGenreDto updateDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                return Forbid();
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} updating genre: {GenreId}", userId, genreId);

            var result = await _genreService.UpdateGenreAsync(genreId, updateDto);

            if (!result.Success)
            {
                _logger.LogWarning("Genre update failed: {Message}", result.Message);
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Xóa thể loại (Admin only)
        /// </summary>
        [HttpDelete("admin/genres/{genreId}")]
        public async Task<ActionResult<ApiResponseDto<bool>>> DeleteGenre(int genreId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                return Forbid();
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} deleting genre: {GenreId}", userId, genreId);

            var result = await _genreService.DeleteGenreAsync(genreId);

            if (!result.Success)
            {
                _logger.LogWarning("Genre deletion failed: {Message}", result.Message);
                return BadRequest(result);
            }

            return Ok(result);
        }
    }
}