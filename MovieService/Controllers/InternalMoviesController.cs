using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Internal;
using MovieService.Services.Interfaces;

namespace MovieService.Controllers
{
    /// <summary>
    /// Internal APIs - Chỉ dành cho các Microservices khác gọi
    /// Sử dụng API Key để xác thực (X-API-Key header)
    /// </summary>
    [ApiController]
    [Route("api/internal/movies")]
    public class InternalMoviesController : ControllerBase
    {
        private readonly IMovieService _movieService;
        private readonly ILogger<InternalMoviesController> _logger;
        private readonly IConfiguration _configuration;

        public InternalMoviesController(
            IMovieService movieService,
            ILogger<InternalMoviesController> logger,
            IConfiguration configuration)
        {
            _movieService = movieService;
            _logger = logger;
            _configuration = configuration;
        }

        /// <summary>
        /// [INTERNAL] Lấy thông tin cơ bản của phim (cho ShowtimeService)
        /// </summary>
        /// <param name="id">ID phim</param>
        /// <returns>Thông tin phim (title, duration, poster...)</returns>
        [HttpGet("{id}/info")]
        public async Task<ActionResult<ApiResponseDto<MovieInfoDto>>> GetMovieInfo(int id)
        {
            try
            {
                // ✅ Validate API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(new ApiResponseDto<MovieInfoDto>
                    {
                        Success = false,
                        Message = "Invalid API Key",
                        Errors = new List<string> { "X-API-Key header is missing or invalid" }
                    });
                }

                var movieInfo = await _movieService.GetMovieInfoForInternalAsync(id);

                if (movieInfo == null)
                {
                    _logger.LogWarning("Movie not found for internal: {MovieId}", id);
                    return NotFound(new ApiResponseDto<MovieInfoDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {id} does not exist" }
                    });
                }

                _logger.LogInformation("Internal service retrieved movie info: {MovieId} - {Title}",
                    id, movieInfo.Title);

                return Ok(new ApiResponseDto<MovieInfoDto>
                {
                    Success = true,
                    Message = "Movie info retrieved successfully",
                    Data = movieInfo
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movie info for internal: {MovieId}", id);
                return StatusCode(500, new ApiResponseDto<MovieInfoDto>
                {
                    Success = false,
                    Message = "An error occurred while retrieving movie info",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// [INTERNAL] Validate phim có thể tạo showtime không
        /// </summary>
        /// <param name="id">ID phim</param>
        /// <returns>Kết quả validate (exists, isActive, status)</returns>
        [HttpGet("{id}/validate")]
        public async Task<ActionResult<ApiResponseDto<MovieValidationDto>>> ValidateMovie(int id)
        {
            try
            {
                // ✅ Validate API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(new ApiResponseDto<MovieValidationDto>
                    {
                        Success = false,
                        Message = "Invalid API Key",
                        Errors = new List<string> { "X-API-Key header is missing or invalid" }
                    });
                }

                var validation = await _movieService.ValidateMovieForInternalAsync(id);

                _logger.LogInformation("Internal service validated movie: {MovieId} - Valid: {IsValid}",
                    id, validation.IsActive);

                return Ok(new ApiResponseDto<MovieValidationDto>
                {
                    Success = true,
                    Message = validation.ValidationMessage,
                    Data = validation
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating movie for internal: {MovieId}", id);
                return StatusCode(500, new ApiResponseDto<MovieValidationDto>
                {
                    Success = false,
                    Message = "An error occurred while validating movie",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        /// <summary>
        /// [INTERNAL] Validate nhiều phim cùng lúc
        /// </summary>
        /// <param name="request">Danh sách MovieIds</param>
        /// <returns>Dictionary MovieId -> IsValid</returns>
        [HttpPost("validate-batch")]
        public async Task<ActionResult<ApiResponseDto<Dictionary<int, bool>>>> ValidateMoviesBatch(
            [FromBody] BatchValidateMoviesDto request)
        {
            try
            {
                // ✅ Validate API Key
                if (!ValidateApiKey())
                {
                    _logger.LogWarning("Invalid API Key from {IP}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(new ApiResponseDto<Dictionary<int, bool>>
                    {
                        Success = false,
                        Message = "Invalid API Key",
                        Errors = new List<string> { "X-API-Key header is missing or invalid" }
                    });
                }

                if (request.MovieIds == null || !request.MovieIds.Any())
                {
                    return BadRequest(new ApiResponseDto<Dictionary<int, bool>>
                    {
                        Success = false,
                        Message = "MovieIds list cannot be empty",
                        Errors = new List<string> { "Please provide at least one movie ID" }
                    });
                }

                var results = await _movieService.ValidateMoviesBatchAsync(request.MovieIds);

                _logger.LogInformation("Internal service validated {Count} movies", request.MovieIds.Count);

                return Ok(new ApiResponseDto<Dictionary<int, bool>>
                {
                    Success = true,
                    Message = $"Validated {request.MovieIds.Count} movies successfully",
                    Data = results
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error batch validating movies");
                return StatusCode(500, new ApiResponseDto<Dictionary<int, bool>>
                {
                    Success = false,
                    Message = "An error occurred while validating movies",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== HELPER METHOD =====

        /// <summary>
        /// Validate API Key từ X-API-Key header
        /// </summary>
        private bool ValidateApiKey()
        {
            var apiKey = Request.Headers["X-API-Key"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogWarning("Missing X-API-Key header");
                return false;
            }

            var validApiKey = _configuration["InternalApiKey"];

            if (string.IsNullOrWhiteSpace(validApiKey))
            {
                _logger.LogError("InternalApiKey not configured in appsettings.json");
                return false;
            }

            if (apiKey != validApiKey)
            {
                _logger.LogWarning("Invalid API Key: {ApiKey}", apiKey);
                return false;
            }

            return true;
        }
    }
}
