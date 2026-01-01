using MovieService.DTOs.Common;
using MovieService.DTOs.Genre;
using MovieService.DTOs.Movie;
using MovieService.DTOs.MovieImage;
using MovieService.DTOs.MoviePerson;
using MovieService.DTOs.Review;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using Microsoft.Extensions.Logging;
using MovieService.Models;
using MovieService.DTOs.Internal;

namespace MovieService.Services
{
    public class MovieService : IMovieService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<MovieService> _logger;

        public MovieService(
            IUnitOfWork unitOfWork,
            ILogger<MovieService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        #region Customer APIs

        // API #1: Lấy danh sách phim với filter
        public async Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetMoviesAsync(MovieFilterDto filter)
        {
            try
            {
                _logger.LogInformation("Getting movies with filter - Search: {Search}, Status: {Status}", 
                    filter.Search, filter.Status);

                var (movies, totalCount) = await _unitOfWork.Movies.GetMoviesAsync(
                    filter.Search,
                    filter.Status,
                    filter.GenreIds,
                    filter.Language,
                    filter.Country,
                    filter.Rating,
                    filter.YearFrom,
                    filter.YearTo,
                    filter.MinRating,
                    filter.SortBy,
                    filter.SortOrder,
                    filter.PageNumber,
                    filter.PageSize
                );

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
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                var paginatedResult = new PaginatedResultDto<MovieListDto>
                {
                    Items = movieDtos,
                    TotalCount = totalCount,
                    PageNumber = filter.PageNumber,
                    PageSize = filter.PageSize
                };

                _logger.LogInformation("Retrieved {Count} movies out of {Total}", movieDtos.Count, totalCount);

                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = true,
                    Message = "Movies retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movies with filter");
                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving movies",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        // API #2: Lấy chi tiết phim theo ID
        public async Task<ApiResponseDto<MovieDetailDto>> GetMovieByIdAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Getting movie detail: {MovieId}", movieId);

                var movie = await _unitOfWork.Movies.GetMovieDetailAsync(movieId);

                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<MovieDetailDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                var movieDetailDto = new MovieDetailDto
                {
                    MovieId = movie.MovieId,
                    Title = movie.Title,
                    Description = movie.Description,
                    Duration = movie.Duration,
                    Language = movie.Language,
                    ReleaseDate = movie.ReleaseDate,
                    Status = movie.Status,
                    PosterUrl = movie.PosterUrl,
                    TrailerUrl = movie.TrailerUrl,
                    Rating = movie.Rating,
                    Country = movie.Country,
                    AverageRating = movie.AverageRating,
                    TotalReviews = movie.TotalReviews,
                    ViewCount = movie.ViewCount,
                    
                    Genres = movie.MovieGenres.Select(mg => new GenreDto
                    {
                        GenreId = mg.Genre.GenreId,
                        Name = mg.Genre.Name,
                        Description = mg.Genre.Description
                    }).ToList(),
                    
                    Cast = movie.MoviePersons
                        .Where(mp => mp.Role == "Actor")
                        .OrderBy(mp => mp.DisplayOrder)
                        .Select(mp => new MoviePersonDto
                        {
                            PersonId = mp.Person.PersonId,
                            Name = mp.Person.Name,
                            PhotoUrl = mp.Person.PhotoUrl,
                            Role = mp.Role,
                            CharacterName = mp.CharacterName,
                            DisplayOrder = mp.DisplayOrder
                        }).ToList(),
                    
                    Directors = movie.MoviePersons
                        .Where(mp => mp.Role == "Director")
                        .OrderBy(mp => mp.DisplayOrder)
                        .Select(mp => new MoviePersonDto
                        {
                            PersonId = mp.Person.PersonId,
                            Name = mp.Person.Name,
                            PhotoUrl = mp.Person.PhotoUrl,
                            Role = mp.Role,
                            DisplayOrder = mp.DisplayOrder
                        }).ToList(),
                    
                    Producers = movie.MoviePersons
                        .Where(mp => mp.Role == "Producer")
                        .OrderBy(mp => mp.DisplayOrder)
                        .Select(mp => new MoviePersonDto
                        {
                            PersonId = mp.Person.PersonId,
                            Name = mp.Person.Name,
                            PhotoUrl = mp.Person.PhotoUrl,
                            Role = mp.Role,
                            DisplayOrder = mp.DisplayOrder
                        }).ToList(),
                    
                    Images = movie.MovieImages
                        .OrderBy(img => img.DisplayOrder)
                        .Select(img => new MovieImageDto
                        {
                            ImageId = img.ImageId,
                            MovieId = img.MovieId,
                            ImageUrl = img.ImageUrl,
                            ImageType = img.ImageType,
                            DisplayOrder = img.DisplayOrder
                        }).ToList(),
                    
                    TopReviews = movie.Reviews
                        .OrderByDescending(r => r.HelpfulCount)
                        .ThenByDescending(r => r.CreatedAt)
                        .Take(5)
                        .Select(r => new ReviewDto
                        {
                            ReviewId = r.ReviewId,
                            MovieId = r.MovieId,
                            UserId = r.UserId,
                            UserName = "User " + r.UserId, // TODO: Lấy từ UserService
                            Rating = r.Rating,
                            Comment = r.Comment,
                            CreatedAt = r.CreatedAt,
                            UpdatedAt = r.UpdatedAt,
                            IsVerified = r.IsVerified,
                            HelpfulCount = r.HelpfulCount
                        }).ToList()
                };

                _logger.LogInformation("Movie detail retrieved successfully: {MovieId} - {Title}", 
                    movie.MovieId, movie.Title);

                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = true,
                    Message = "Movie retrieved successfully",
                    Data = movieDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movie detail: {MovieId}", movieId);
                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while retrieving movie details",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        // API #3: Lấy phim thịnh hành (trending - view count cao)
        public async Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetTrendingMoviesAsync(
            int pageNumber, 
            int pageSize)
        {
            try
            {
                _logger.LogInformation("Getting trending movies - Page: {Page}, Size: {Size}", 
                    pageNumber, pageSize);

                var movies = await _unitOfWork.Movies.GetTrendingMoviesAsync(pageNumber, pageSize);
                var totalCount = await _unitOfWork.Movies.CountAsync();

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
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                var paginatedResult = new PaginatedResultDto<MovieListDto>
                {
                    Items = movieDtos,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };

                _logger.LogInformation("Retrieved {Count} trending movies", movieDtos.Count);

                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = true,
                    Message = "Trending movies retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting trending movies");
                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving trending movies",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        // API #4: Lấy phim đánh giá cao nhất
        public async Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetTopRatedMoviesAsync(
            int pageNumber, 
            int pageSize)
        {
            try
            {
                _logger.LogInformation("Getting top rated movies - Page: {Page}, Size: {Size}", 
                    pageNumber, pageSize);

                var movies = await _unitOfWork.Movies.GetTopRatedMoviesAsync(pageNumber, pageSize);
                var totalCount = await _unitOfWork.Movies.CountAsync();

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
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                var paginatedResult = new PaginatedResultDto<MovieListDto>
                {
                    Items = movieDtos,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };

                _logger.LogInformation("Retrieved {Count} top rated movies", movieDtos.Count);

                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = true,
                    Message = "Top rated movies retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top rated movies");
                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving top rated movies",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        // API #6: Tăng view count cho phim
        public async Task<ApiResponseDto<bool>> IncrementViewCountAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Incrementing view count for movie: {MovieId}", movieId);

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

                await _unitOfWork.Movies.IncrementViewCountAsync(movieId);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("View count incremented for movie: {MovieId}", movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "View count incremented successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing view count for movie: {MovieId}", movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while incrementing view count",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion

        #region Admin APIs (TODO - Implement later)

        public async Task<ApiResponseDto<MovieDetailDto>> CreateMovieAsync(CreateMovieDto createDto)
        {
            try
            {
                _logger.LogInformation("Creating new movie: {Title}", createDto.Title);

                // Validate genres exist
                if (createDto.GenreIds.Any())
                {
                    foreach (var genreId in createDto.GenreIds)
                    {
                        var genreExists = await _unitOfWork.Genres.ExistsAsync(g => g.GenreId == genreId);
                        if (!genreExists)
                        {
                            _logger.LogWarning("Genre not found: {GenreId}", genreId);
                            return new ApiResponseDto<MovieDetailDto>
                            {
                                Success = false,
                                Message = "One or more genres do not exist",
                                Errors = new List<string> { $"Genre with ID {genreId} does not exist" }
                            };
                        }
                    }
                }

                var movie = new Movie
                {
                    Title = createDto.Title,
                    Description = createDto.Description,
                    Duration = createDto.Duration,
                    Language = createDto.Language,
                    ReleaseDate = DateTime.SpecifyKind(createDto.ReleaseDate, DateTimeKind.Utc),
                    Status = createDto.Status,
                    PosterUrl = createDto.PosterUrl,
                    TrailerUrl = createDto.TrailerUrl,
                    Rating = createDto.Rating,
                    Country = createDto.Country,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Movies.AddAsync(movie);
                await _unitOfWork.SaveChangesAsync();

                // Add genres if provided
                if (createDto.GenreIds.Any())
                {
                    var movieGenres = createDto.GenreIds.Select(genreId => new MovieGenre
                    {
                        MovieId = movie.MovieId,
                        GenreId = genreId
                    });

                    await _unitOfWork.MovieGenres.AddRangeAsync(movieGenres);
                    await _unitOfWork.SaveChangesAsync();
                }

                // Get full movie detail
                var movieDetail = await _unitOfWork.Movies.GetMovieDetailAsync(movie.MovieId);

                var movieDetailDto = MapToMovieDetailDto(movieDetail!);

                _logger.LogInformation("Movie created successfully: {MovieId} - {Title}",
                    movie.MovieId, movie.Title);

                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = true,
                    Message = "Movie created successfully",
                    Data = movieDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating movie");
                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while creating the movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<MovieDetailDto>> UpdateMovieAsync(int movieId, UpdateMovieDto updateDto)
        {
            try
            {
                _logger.LogInformation("Updating movie: {MovieId}", movieId);

                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);

                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<MovieDetailDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Update fields
                movie.Title = updateDto.Title;
                movie.Description = updateDto.Description;
                movie.Duration = updateDto.Duration;
                movie.Language = updateDto.Language;
                movie.ReleaseDate = updateDto.ReleaseDate;
                movie.Status = updateDto.Status;
                movie.PosterUrl = updateDto.PosterUrl;
                movie.TrailerUrl = updateDto.TrailerUrl;
                movie.Rating = updateDto.Rating;
                movie.Country = updateDto.Country;
                movie.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Movies.Update(movie);
                await _unitOfWork.SaveChangesAsync();

                // Get updated movie detail
                var movieDetail = await _unitOfWork.Movies.GetMovieDetailAsync(movieId);
                var movieDetailDto = MapToMovieDetailDto(movieDetail!);

                _logger.LogInformation("Movie updated successfully: {MovieId} - {Title}",
                    movieId, movie.Title);

                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = true,
                    Message = "Movie updated successfully",
                    Data = movieDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating movie: {MovieId}", movieId);
                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while updating the movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<bool>> DeleteMovieAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Soft deleting movie: {MovieId}", movieId);

                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);

                if (movie == null)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                if (movie.IsDeleted)
                {
                    _logger.LogWarning("Movie already deleted: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie is already deleted",
                        Errors = new List<string> { "This movie has already been deleted" }
                    };
                }

                movie.IsDeleted = true;
                movie.DeletedAt = DateTime.UtcNow;

                _unitOfWork.Movies.Update(movie);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Movie soft deleted successfully: {MovieId}", movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Movie deleted successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting movie: {MovieId}", movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while deleting the movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<MovieDetailDto>> RestoreMovieAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Restoring movie: {MovieId}", movieId);

                // Get movie including deleted ones
                var movie = await _unitOfWork.Movies.GetMovieIncludingDeletedAsync(movieId);

                if (movie == null)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<MovieDetailDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                if (!movie.IsDeleted)
                {
                    _logger.LogWarning("Movie is not deleted: {MovieId}", movieId);
                    return new ApiResponseDto<MovieDetailDto>
                    {
                        Success = false,
                        Message = "Movie is not deleted",
                        Errors = new List<string> { "This movie is not in deleted state" }
                    };
                }

                movie.IsDeleted = false;
                movie.DeletedAt = null;
                movie.UpdatedAt = DateTime.UtcNow;

                _unitOfWork.Movies.Update(movie);
                await _unitOfWork.SaveChangesAsync();

                // Get restored movie detail
                var movieDetail = await _unitOfWork.Movies.GetMovieDetailAsync(movieId);
                var movieDetailDto = MapToMovieDetailDto(movieDetail!);

                _logger.LogInformation("Movie restored successfully: {MovieId}", movieId);

                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = true,
                    Message = "Movie restored successfully",
                    Data = movieDetailDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring movie: {MovieId}", movieId);
                return new ApiResponseDto<MovieDetailDto>
                {
                    Success = false,
                    Message = "An error occurred while restoring the movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<bool>> PermanentDeleteMovieAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Permanently deleting movie: {MovieId}", movieId);

                // Get movie including deleted ones
                var movie = await _unitOfWork.Movies.GetMovieIncludingDeletedAsync(movieId);

                if (movie == null)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                if (!movie.IsDeleted)
                {
                    _logger.LogWarning("Movie must be soft deleted first: {MovieId}", movieId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Movie must be soft deleted before permanent deletion",
                        Errors = new List<string> { "Please soft delete the movie first" }
                    };
                }

                _unitOfWork.Movies.Delete(movie);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Movie permanently deleted: {MovieId}", movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Movie permanently deleted successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error permanently deleting movie: {MovieId}", movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while permanently deleting the movie",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetDeletedMoviesAsync(
            int pageNumber,
            int pageSize)
        {
            try
            {
                _logger.LogInformation("Getting deleted movies - Page: {Page}, Size: {Size}",
                    pageNumber, pageSize);

                var movies = await _unitOfWork.Movies.GetDeletedMoviesAsync(pageNumber, pageSize);
                var totalCount = await _unitOfWork.Movies.CountAsync(m => m.IsDeleted);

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
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                var paginatedResult = new PaginatedResultDto<MovieListDto>
                {
                    Items = movieDtos,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };

                _logger.LogInformation("Retrieved {Count} deleted movies out of {Total}",
                    movieDtos.Count, totalCount);

                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = true,
                    Message = "Deleted movies retrieved successfully",
                    Data = paginatedResult
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting deleted movies");
                return new ApiResponseDto<PaginatedResultDto<MovieListDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving deleted movies",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion

        #region Helper Methods

        private MovieDetailDto MapToMovieDetailDto(Movie movie)
        {
            return new MovieDetailDto
            {
                MovieId = movie.MovieId,
                Title = movie.Title,
                Description = movie.Description,
                Duration = movie.Duration,
                Language = movie.Language,
                ReleaseDate = movie.ReleaseDate,
                Status = movie.Status,
                PosterUrl = movie.PosterUrl,
                TrailerUrl = movie.TrailerUrl,
                Rating = movie.Rating,
                Country = movie.Country,
                AverageRating = movie.AverageRating,
                TotalReviews = movie.TotalReviews,
                ViewCount = movie.ViewCount,

                Genres = movie.MovieGenres.Select(mg => new GenreDto
                {
                    GenreId = mg.Genre.GenreId,
                    Name = mg.Genre.Name,
                    Description = mg.Genre.Description
                }).ToList(),

                Cast = movie.MoviePersons
                    .Where(mp => mp.Role == "Actor")
                    .OrderBy(mp => mp.DisplayOrder)
                    .Select(mp => new MoviePersonDto
                    {
                        PersonId = mp.Person.PersonId,
                        Name = mp.Person.Name,
                        PhotoUrl = mp.Person.PhotoUrl,
                        Role = mp.Role,
                        CharacterName = mp.CharacterName,
                        DisplayOrder = mp.DisplayOrder
                    }).ToList(),

                Directors = movie.MoviePersons
                    .Where(mp => mp.Role == "Director")
                    .OrderBy(mp => mp.DisplayOrder)
                    .Select(mp => new MoviePersonDto
                    {
                        PersonId = mp.Person.PersonId,
                        Name = mp.Person.Name,
                        PhotoUrl = mp.Person.PhotoUrl,
                        Role = mp.Role,
                        DisplayOrder = mp.DisplayOrder
                    }).ToList(),

                Producers = movie.MoviePersons
                    .Where(mp => mp.Role == "Producer")
                    .OrderBy(mp => mp.DisplayOrder)
                    .Select(mp => new MoviePersonDto
                    {
                        PersonId = mp.Person.PersonId,
                        Name = mp.Person.Name,
                        PhotoUrl = mp.Person.PhotoUrl,
                        Role = mp.Role,
                        DisplayOrder = mp.DisplayOrder
                    }).ToList(),

                Images = movie.MovieImages
                    .OrderBy(img => img.DisplayOrder)
                    .Select(img => new MovieImageDto
                    {
                        ImageId = img.ImageId,
                        MovieId = img.MovieId,
                        ImageUrl = img.ImageUrl,
                        ImageType = img.ImageType,
                        DisplayOrder = img.DisplayOrder
                    }).ToList(),

                TopReviews = movie.Reviews
                    .OrderByDescending(r => r.HelpfulCount)
                    .ThenByDescending(r => r.CreatedAt)
                    .Take(5)
                    .Select(r => new ReviewDto
                    {
                        ReviewId = r.ReviewId,
                        MovieId = r.MovieId,
                        UserId = r.UserId,
                        UserName = "User " + r.UserId,
                        Rating = r.Rating,
                        Comment = r.Comment,
                        CreatedAt = r.CreatedAt,
                        UpdatedAt = r.UpdatedAt,
                        IsVerified = r.IsVerified,
                        HelpfulCount = r.HelpfulCount
                    }).ToList()
            };
        }

        #endregion


        #region Staff APIs (TODO - Implement later)

        public Task<ApiResponseDto<MovieListDto>> UpdateMovieStatusAsync(int movieId, UpdateMovieStatusDto statusDto)
        {
            throw new NotImplementedException();
        }

        public Task<ApiResponseDto<List<MovieListDto>>> GetPopularMoviesAsync(DateTime from, DateTime to)
        {
            throw new NotImplementedException();
        }

        #endregion

        #region Internal APIs

        public async Task<MovieInfoDto?> GetMovieInfoForInternalAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Internal service getting movie info: {MovieId}", movieId);

                var movie = await _unitOfWork.Movies.GetMovieDetailAsync(movieId);

                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found for internal: {MovieId}", movieId);
                    return null;
                }

                // Lấy backdrop từ images nếu có
                var backdropImage = movie.MovieImages
                    .FirstOrDefault(img => img.ImageType == "Backdrop");

                return new MovieInfoDto
                {
                    MovieId = movie.MovieId,
                    Title = movie.Title,
                    Duration = movie.Duration,
                    Status = movie.Status,
                    Rating = movie.Rating,
                    PosterUrl = movie.PosterUrl,
                    BackdropUrl = backdropImage?.ImageUrl,
                    Description = movie.Description,
                    Genres = movie.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movie info for internal: {MovieId}", movieId);
                throw;
            }
        }

        public async Task<MovieValidationDto> ValidateMovieForInternalAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Internal service validating movie: {MovieId}", movieId);

                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);

                if (movie == null || movie.IsDeleted)
                {
                    return new MovieValidationDto
                    {
                        MovieId = movieId,
                        Exists = false,
                        IsActive = false,
                        Status = "NotFound",
                        ValidationMessage = $"Movie with ID {movieId} does not exist"
                    };
                }

                bool isActive = movie.Status == "NowShowing";

                return new MovieValidationDto
                {
                    MovieId = movieId,
                    Exists = true,
                    IsActive = isActive,
                    Status = movie.Status,
                    ValidationMessage = isActive
                        ? "Movie is valid for showtime creation"
                        : $"Movie status is '{movie.Status}', not 'NowShowing'"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating movie for internal: {MovieId}", movieId);
                throw;
            }
        }

        public async Task<Dictionary<int, bool>> ValidateMoviesBatchAsync(List<int> movieIds)
        {
            try
            {
                _logger.LogInformation("Internal service validating {Count} movies", movieIds.Count);

                var result = new Dictionary<int, bool>();

                foreach (var movieId in movieIds)
                {
                    var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                    bool isValid = movie != null && !movie.IsDeleted && movie.Status == "NowShowing";
                    result[movieId] = isValid;
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error batch validating movies");
                throw;
            }
        }

        #endregion

    }
}