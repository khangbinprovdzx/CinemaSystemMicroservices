using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.Movie;
using MovieService.DTOs.MovieImage;
using MovieService.Services.Interfaces;

namespace MovieService.Controllers
{
    [ApiController]
    [Route("api/movies")]
    public class MoviesController : ControllerBase
    {
        private readonly IMovieService _movieService;
        private readonly ILogger<MoviesController> _logger;

        public MoviesController(
            IMovieService movieService,
            ILogger<MoviesController> logger)
        {
            _movieService = movieService;
            _logger = logger;
        }

        /// <summary>
        /// API #1: Lấy danh sách phim với filter, search, phân trang (Public)
        /// </summary>
        /// <remarks>
        /// Hỗ trợ filter theo: Status, GenreIds, Language, Country, Rating, Year, MinRating
        /// Hỗ trợ sort theo: ReleaseDate, Title, AverageRating, ViewCount
        /// </remarks>
        [HttpGet]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<MovieListDto>>>> GetMovies(
            [FromQuery] MovieFilterDto filter)
        {
            _logger.LogInformation("Customer getting movies - Search: {Search}, Status: {Status}", 
                filter.Search, filter.Status);

            var result = await _movieService.GetMoviesAsync(filter);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #2: Lấy chi tiết 1 phim (Public)
        /// </summary>
        /// <remarks>
        /// Bao gồm: thông tin phim, thể loại, cast, đạo diễn, nhà sản xuất, ảnh, top reviews
        /// </remarks>
        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<MovieDetailDto>>> GetMovieById(int id)
        {
            _logger.LogInformation("Customer getting movie detail: {MovieId}", id);

            var result = await _movieService.GetMovieByIdAsync(id);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #3: Lấy phim thịnh hành - view count cao (Public)
        /// </summary>
        [HttpGet("trending")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<MovieListDto>>>> GetTrendingMovies(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            _logger.LogInformation("Customer getting trending movies - Page: {Page}, Size: {Size}", 
                pageNumber, pageSize);

            var result = await _movieService.GetTrendingMoviesAsync(pageNumber, pageSize);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #4: Lấy phim đánh giá cao nhất (Public)
        /// </summary>
        [HttpGet("top-rated")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<MovieListDto>>>> GetTopRatedMovies(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            _logger.LogInformation("Customer getting top rated movies - Page: {Page}, Size: {Size}", 
                pageNumber, pageSize);

            var result = await _movieService.GetTopRatedMoviesAsync(pageNumber, pageSize);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// API #5: Lấy tất cả ảnh của 1 phim (Public)
        /// </summary>
        /// <remarks>
        /// Bao gồm: Poster, Backdrop, Screenshot
        /// </remarks>
        [HttpGet("{id}/images")]
        public async Task<ActionResult<ApiResponseDto<List<MovieImageDto>>>> GetMovieImages(int id)
        {
            _logger.LogInformation("Customer getting images for movie: {MovieId}", id);

            // Lấy chi tiết phim để get images
            var movieResult = await _movieService.GetMovieByIdAsync(id);

            if (!movieResult.Success)
            {
                return NotFound(new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = false,
                    Message = "Movie not found",
                    Errors = movieResult.Errors
                });
            }

            var images = movieResult.Data!.Images;

            return Ok(new ApiResponseDto<List<MovieImageDto>>
            {
                Success = true,
                Message = "Movie images retrieved successfully",
                Data = images
            });
        }

        /// <summary>
        /// API #6: Tăng view count cho phim (Public)
        /// </summary>
        /// <remarks>
        /// Được gọi khi user xem trang chi tiết phim hoặc xem trailer
        /// </remarks>
        [HttpPost("{id}/view")]
        public async Task<ActionResult<ApiResponseDto<bool>>> IncrementViewCount(int id)
        {
            _logger.LogInformation("Incrementing view count for movie: {MovieId}", id);

            var result = await _movieService.IncrementViewCountAsync(id);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
    }
}