using MovieService.DTOs.Common;
using MovieService.DTOs.MovieGenre;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MovieService.Services
{
    public class MovieGenreService : IMovieGenreService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<MovieGenreService> _logger;

        public MovieGenreService(
            IUnitOfWork unitOfWork,
            ILogger<MovieGenreService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// API #40: Thêm thể loại cho phim
        /// </summary>
        public async Task<ApiResponseDto<bool>> AddGenresToMovieAsync(int movieId, AddMovieGenreDto addDto)
        {
            try
            {
                _logger.LogInformation("Adding genres to movie: {MovieId}, GenreIds: {GenreIds}", 
                    movieId, string.Join(", ", addDto.GenreIds));

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Kiểm tra danh sách GenreIds có rỗng không
                if (!addDto.GenreIds.Any())
                {
                    _logger.LogWarning("Genre list is empty for movie: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Genre list cannot be empty",
                        Errors = new List<string> { "Please provide at least one genre" }
                    };
                }

                // Kiểm tra tất cả genres có tồn tại không
                var errors = new List<string>();
                foreach (var genreId in addDto.GenreIds)
                {
                    var genreExists = await _unitOfWork.Genres.ExistsAsync(g => g.GenreId == genreId);
                    if (!genreExists)
                    {
                        errors.Add($"Genre with ID {genreId} does not exist");
                        _logger.LogWarning("Genre not found: {GenreId}", genreId);
                    }
                }

                if (errors.Any())
                {
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "One or more genres do not exist",
                        Errors = errors
                    };
                }

                // Lấy danh sách genres hiện tại của phim
                var existingGenres = await _unitOfWork.MovieGenres.GetGenresByMovieIdAsync(movieId);
                var existingGenreIds = existingGenres.Select(mg => mg.GenreId).ToHashSet();

                // Lọc ra những genres chưa có
                var newGenreIds = addDto.GenreIds.Where(id => !existingGenreIds.Contains(id)).ToList();

                if (!newGenreIds.Any())
                {
                    _logger.LogInformation("All genres already exist for movie: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = true,
                        Message = "All genres already exist for this movie",
                        Data = true
                    };
                }

                // Thêm các genres mới
                var movieGenres = newGenreIds.Select(genreId => new MovieGenre
                {
                    MovieId = movieId,
                    GenreId = genreId
                });

                await _unitOfWork.MovieGenres.AddRangeAsync(movieGenres);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully added {Count} genres to movie: {MovieId}", 
                    newGenreIds.Count, movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = $"Successfully added {newGenreIds.Count} genre(s) to movie",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding genres to movie: {MovieId}", movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while adding genres to movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #41: Xóa thể loại khỏi phim
        /// </summary>
        public async Task<ApiResponseDto<bool>> RemoveGenreFromMovieAsync(int movieId, int genreId)
        {
            try
            {
                _logger.LogInformation("Removing genre {GenreId} from movie {MovieId}", genreId, movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Kiểm tra genre có tồn tại không
                var genreExists = await _unitOfWork.Genres.ExistsAsync(g => g.GenreId == genreId);
                if (!genreExists)
                {
                    _logger.LogWarning("Genre not found: {GenreId}", genreId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Genre not found",
                        Errors = new List<string> { $"Genre with ID {genreId} does not exist" }
                    };
                }

                // Kiểm tra MovieGenre có tồn tại không
                var movieGenreExists = await _unitOfWork.MovieGenres.ExistsAsync(
                    mg => mg.MovieId == movieId && mg.GenreId == genreId);

                if (!movieGenreExists)
                {
                    _logger.LogWarning("Genre {GenreId} is not associated with movie {MovieId}", genreId, movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Genre is not associated with this movie",
                        Errors = new List<string> { $"Genre {genreId} is not linked to movie {movieId}" }
                    };
                }

                // Xóa mối quan hệ MovieGenre
                await _unitOfWork.MovieGenres.DeleteByMovieAndGenreAsync(movieId, genreId);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully removed genre {GenreId} from movie {MovieId}", genreId, movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Genre removed from movie successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing genre {GenreId} from movie {MovieId}", genreId, movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while removing genre from movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// Helper: Lấy danh sách GenreIds của một phim
        /// </summary>
        public async Task<ApiResponseDto<List<int>>> GetGenreIdsByMovieAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Getting genre IDs for movie: {MovieId}", movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<List<int>>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                var movieGenres = await _unitOfWork.MovieGenres.GetGenresByMovieIdAsync(movieId);
                var genreIds = movieGenres.Select(mg => mg.GenreId).ToList();

                _logger.LogInformation("Retrieved {Count} genres for movie: {MovieId}", genreIds.Count, movieId);

                return new ApiResponseDto<List<int>>
                {
                    Success = true,
                    Message = "Genre IDs retrieved successfully",
                    Data = genreIds
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting genre IDs for movie: {MovieId}", movieId);
                return new ApiResponseDto<List<int>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving genre IDs",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}