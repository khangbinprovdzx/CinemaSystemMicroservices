using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.MoviePerson;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/admin/movies/{movieId}/persons")]
    public class AdminMoviePersonController : ControllerBase
    {
        private readonly IMoviePersonService _moviePersonService;
        private readonly ILogger<AdminMoviePersonController> _logger;

        public AdminMoviePersonController(
            IMoviePersonService moviePersonService,
            ILogger<AdminMoviePersonController> logger)
        {
            _moviePersonService = moviePersonService;
            _logger = logger;
        }

        /// <summary>
        /// API #42: Thêm người vào phim (cast/crew)
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="addDto">Thông tin người cần thêm (PersonId, Role, CharacterName, DisplayOrder)</param>
        /// <returns>Thông tin người vừa thêm vào phim</returns>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<MoviePersonDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<MoviePersonDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<MoviePersonDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AddPersonToMovie(
            int movieId, 
            [FromBody] AddMoviePersonDto addDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to add person to movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MoviePersonDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can add persons to movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} adding person {PersonId} with role {Role} to movie {MovieId}", 
                userId, addDto.PersonId, addDto.Role, movieId);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<MoviePersonDto>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _moviePersonService.AddPersonToMovieAsync(movieId, addDto);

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
        /// API #43: Cập nhật vai trò của người trong phim
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="personId">ID của người</param>
        /// <param name="updateDto">Thông tin cập nhật (Role, CharacterName, DisplayOrder)</param>
        /// <returns>Thông tin người sau khi cập nhật</returns>
        [HttpPut("{personId}")]
        [ProducesResponseType(typeof(ApiResponseDto<MoviePersonDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<MoviePersonDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<MoviePersonDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateMoviePerson(
            int movieId, 
            int personId, 
            [FromBody] UpdateMoviePersonDto updateDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to update person {PersonId} in movie {MovieId}", 
                    personId, movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MoviePersonDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can update movie persons" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} updating person {PersonId} in movie {MovieId}", 
                userId, personId, movieId);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<MoviePersonDto>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _moviePersonService.UpdateMoviePersonAsync(movieId, personId, updateDto);

            if (!result.Success)
            {
                if (result.Message.Contains("not found") || result.Message.Contains("not associated"))
                {
                    return NotFound(result);
                }
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #44: Xóa người khỏi phim
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="personId">ID của người cần xóa</param>
        /// <param name="role">Vai trò cần xóa (Director, Actor, Producer, Writer)</param>
        /// <returns>Kết quả xóa</returns>
        [HttpDelete("{personId}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RemovePersonFromMovie(
            int movieId, 
            int personId,
            [FromQuery] string role = "Actor")
        {
            // ✅ Kiểm tra role thủ công
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            if (userRole != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to remove person {PersonId} from movie {MovieId}", 
                    personId, movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can remove persons from movies" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} removing person {PersonId} with role {Role} from movie {MovieId}", 
                userId, personId, role, movieId);

            // Validate role
            var validRoles = new[] { "Director", "Actor", "Producer", "Writer" };
            if (!validRoles.Contains(role))
            {
                return BadRequest(new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Invalid role",
                    Errors = new List<string> 
                    { 
                        $"Role must be one of: {string.Join(", ", validRoles)}" 
                    }
                });
            }

            var result = await _moviePersonService.RemovePersonFromMovieAsync(movieId, personId, role);

            if (!result.Success)
            {
                if (result.Message.Contains("not found") || result.Message.Contains("not in"))
                {
                    return NotFound(result);
                }
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Lấy danh sách người trong phim (for debugging)
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <returns>Danh sách người trong phim</returns>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<List<MoviePersonDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<List<MoviePersonDto>>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPersonsByMovie(int movieId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get persons for movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<List<MoviePersonDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access this endpoint" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting persons for movie: {MovieId}", userId, movieId);

            var result = await _moviePersonService.GetPersonsByMovieAsync(movieId);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
    }
}