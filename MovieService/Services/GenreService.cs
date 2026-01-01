using MovieService.DTOs.Common;
using MovieService.DTOs.Genre;
using MovieService.DTOs.Movie;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace MovieService.Services
{
    public class GenreService : IGenreService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<GenreService> _logger;

        public GenreService(
            IUnitOfWork unitOfWork,
            ILogger<GenreService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<ApiResponseDto<GenreDto>> CreateGenreAsync(CreateGenreDto createDto)
        {
            try
            {
                _logger.LogInformation("Creating new genre: {Name}", createDto.Name);

                // Kiểm tra tên thể loại đã tồn tại
                var existingGenre = await _unitOfWork.Genres.GetGenreByNameAsync(createDto.Name);
                if (existingGenre != null)
                {
                    _logger.LogWarning("Genre creation failed: Name {Name} already exists", createDto.Name);
                    return new ApiResponseDto<GenreDto>
                    {
                        Success = false,
                        Message = "Genre name already exists",
                        Errors = new List<string> { $"A genre with name '{createDto.Name}' already exists" }
                    };
                }

                // Tạo genre mới
                var genre = new Genre
                {
                    Name = createDto.Name,
                    Description = createDto.Description
                };

                await _unitOfWork.Genres.AddAsync(genre);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Genre created successfully: {GenreId} - {Name}", genre.GenreId, genre.Name);

                var genreDto = new GenreDto
                {
                    GenreId = genre.GenreId,
                    Name = genre.Name,
                    Description = genre.Description,
                    MovieCount = 0
                };

                return new ApiResponseDto<GenreDto>
                {
                    Success = true,
                    Message = "Genre created successfully",
                    Data = genreDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating genre: {Name}", createDto.Name);
                return new ApiResponseDto<GenreDto>
                {
                    Success = false,
                    Message = "An error occurred while creating the genre",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<GenreDto>> UpdateGenreAsync(int genreId, UpdateGenreDto updateDto)
        {
            try
            {
                _logger.LogInformation("Updating genre: {GenreId}", genreId);

                // Kiểm tra genre có tồn tại không
                var genre = await _unitOfWork.Genres.GetByIdAsync(genreId);
                if (genre == null)
                {
                    _logger.LogWarning("Genre not found: {GenreId}", genreId);
                    return new ApiResponseDto<GenreDto>
                    {
                        Success = false,
                        Message = "Genre not found",
                        Errors = new List<string> { $"Genre with ID {genreId} does not exist" }
                    };
                }

                // Kiểm tra tên mới có trùng với genre khác không
                if (updateDto.Name != genre.Name)
                {
                    var existingGenre = await _unitOfWork.Genres.GetGenreByNameAsync(updateDto.Name);
                    if (existingGenre != null && existingGenre.GenreId != genreId)
                    {
                        _logger.LogWarning("Genre update failed: Name {Name} already exists", updateDto.Name);
                        return new ApiResponseDto<GenreDto>
                        {
                            Success = false,
                            Message = "Genre name already exists",
                            Errors = new List<string> { $"A genre with name '{updateDto.Name}' already exists" }
                        };
                    }
                }

                // Cập nhật thông tin
                genre.Name = updateDto.Name;
                genre.Description = updateDto.Description;

                _unitOfWork.Genres.Update(genre);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Genre updated successfully: {GenreId} - {Name}", genre.GenreId, genre.Name);

                // Lấy số lượng phim
                var movieCount = await _unitOfWork.MovieGenres.CountAsync(mg => mg.GenreId == genreId);

                var genreDto = new GenreDto
                {
                    GenreId = genre.GenreId,
                    Name = genre.Name,
                    Description = genre.Description,
                    MovieCount = movieCount
                };

                return new ApiResponseDto<GenreDto>
                {
                    Success = true,
                    Message = "Genre updated successfully",
                    Data = genreDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating genre: {GenreId}", genreId);
                return new ApiResponseDto<GenreDto>
                {
                    Success = false,
                    Message = "An error occurred while updating the genre",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<bool>> DeleteGenreAsync(int genreId)
        {
            try
            {
                _logger.LogInformation("Deleting genre: {GenreId}", genreId);

                // Kiểm tra genre có tồn tại không
                var genre = await _unitOfWork.Genres.GetByIdAsync(genreId);
                if (genre == null)
                {
                    _logger.LogWarning("Genre not found: {GenreId}", genreId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Genre not found",
                        Errors = new List<string> { $"Genre with ID {genreId} does not exist" }
                    };
                }

                // Kiểm tra xem có phim nào đang dùng genre này không
                var movieCount = await _unitOfWork.MovieGenres.CountAsync(mg => mg.GenreId == genreId);
                if (movieCount > 0)
                {
                    _logger.LogWarning("Cannot delete genre {GenreId}: {Count} movies are using this genre", genreId, movieCount);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Cannot delete genre",
                        Errors = new List<string> { $"This genre is being used by {movieCount} movie(s). Please remove the genre from all movies before deleting." }
                    };
                }

                // Xóa genre
                _unitOfWork.Genres.Delete(genre);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Genre deleted successfully: {GenreId}", genreId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Genre deleted successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting genre: {GenreId}", genreId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while deleting the genre",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<List<GenreDto>>> GetAllGenresAsync()
        {
            try
            {
                _logger.LogInformation("Getting all genres");

                var genres = await _unitOfWork.Genres.GetGenresWithMovieCountAsync();

                var genreDtos = genres.Select(g => new GenreDto
                {
                    GenreId = g.GenreId,
                    Name = g.Name,
                    Description = g.Description,
                    MovieCount = g.MovieGenres?.Count ?? 0
                }).ToList();

                _logger.LogInformation("Retrieved {Count} genres", genreDtos.Count);

                return new ApiResponseDto<List<GenreDto>>
                {
                    Success = true,
                    Message = "Genres retrieved successfully",
                    Data = genreDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all genres");
                return new ApiResponseDto<List<GenreDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving genres",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<GenreDto>> GetGenreByIdAsync(int genreId)
        {
            try
            {
                _logger.LogInformation("Getting genre by ID: {GenreId}", genreId);

                var genre = await _unitOfWork.Genres.GetByIdAsync(genreId);
                if (genre == null)
                {
                    _logger.LogWarning("Genre not found: {GenreId}", genreId);
                    return new ApiResponseDto<GenreDto>
                    {
                        Success = false,
                        Message = "Genre not found",
                        Errors = new List<string> { $"Genre with ID {genreId} does not exist" }
                    };
                }

                // Đếm số lượng phim
                var movieCount = await _unitOfWork.MovieGenres.CountAsync(mg => mg.GenreId == genreId);

                var genreDto = new GenreDto
                {
                    GenreId = genre.GenreId,
                    Name = genre.Name,
                    Description = genre.Description,
                    MovieCount = movieCount
                };

                return new ApiResponseDto<GenreDto>
                {
                    Success = true,
                    Message = "Genre retrieved successfully",
                    Data = genreDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting genre: {GenreId}", genreId);
                return new ApiResponseDto<GenreDto>
                {
                    Success = false,
                    Message = "An error occurred while retrieving the genre",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetMoviesByGenreAsync(
            int genreId, 
            int pageNumber, 
            int pageSize)
        {
            try
            {
                _logger.LogInformation("Getting movies by genre: {GenreId}, Page: {PageNumber}, Size: {PageSize}", 
                    genreId, pageNumber, pageSize);

                // Kiểm tra genre có tồn tại không
                var genreExists = await _unitOfWork.Genres.ExistsAsync(g => g.GenreId == genreId);
                if (!genreExists)
                {
                    _logger.LogWarning("Genre not found: {GenreId}", genreId);
                    return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                    {
                        Success = false,
                        Message = "Genre not found",
                        Errors = new List<string> { $"Genre with ID {genreId} does not exist" }
                    };
                }

                // Validate pagination parameters
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                // Lấy danh sách phim theo genre
                var movies = await _unitOfWork.Movies.GetMoviesByGenreAsync(genreId, pageNumber, pageSize);
                var totalCount = await _unitOfWork.MovieGenres.CountAsync(mg => mg.GenreId == genreId);

                var movieDtos = movies.Select(m => new MovieListDto
                {
                    MovieId = m.MovieId,
                    Title = m.Title,
                    PosterUrl = m.PosterUrl,
                    Duration = m.Duration,
                    Language = m.Language,
                    ReleaseDate = m.ReleaseDate,
                    Status = m.Status,
                    Rating = m.Rating,
                    AverageRating = m.AverageRating,
                    TotalReviews = m.TotalReviews,
                    Genres = m.MovieGenres?.Select(mg => mg.Genre.Name).ToList() ?? new List<string>()
                }).ToList();

                var paginatedResult = new PaginatedResultDto<MovieListDto>
                {
                    Items = movieDtos,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };

                _logger.LogInformation("Retrieved {Count} movies for genre {GenreId}", movieDtos.Count, genreId);

                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = true,
                    Message = "Movies retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movies by genre: {GenreId}", genreId);
                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving movies",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}