using MovieService.DTOs.Common;
using MovieService.DTOs.Favorite;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;

namespace MovieService.Services
{
    public class FavoriteService : IFavoriteService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFavoriteRepository _favoriteRepository;
        private readonly IMovieRepository _movieRepository;
        private readonly ILogger<FavoriteService> _logger;

        public FavoriteService(
            IUnitOfWork unitOfWork,
            IFavoriteRepository favoriteRepository,
            IMovieRepository movieRepository,
            ILogger<FavoriteService> logger)
        {
            _unitOfWork = unitOfWork;
            _favoriteRepository = favoriteRepository;
            _movieRepository = movieRepository;
            _logger = logger;
        }

        /// <summary>
        /// 18. GET /api/favorites - Lấy danh sách phim yêu thích của user
        /// </summary>
        public async Task<ApiResponseDto<PaginatedResultDto<FavoriteDto>>> GetFavoritesByUserAsync(
            int userId, 
            int pageNumber, 
            int pageSize)
        {
            try
            {
                var (favorites, totalCount) = await _favoriteRepository.GetFavoritesByUserAsync(
                    userId, 
                    pageNumber, 
                    pageSize);

                if (!favorites.Any())
                {
                    return new ApiResponseDto<PaginatedResultDto<FavoriteDto>>
                    {
                        Success = true,
                        Message = "Bạn chưa có phim yêu thích nào",
                        Data = new PaginatedResultDto<FavoriteDto>
                        {
                            Items = new List<FavoriteDto>(),
                            TotalCount = 0,
                            PageNumber = pageNumber,
                            PageSize = pageSize
                        }
                    };
                }

                // Map sang DTO
                var favoriteDtos = favorites.Select(f => new FavoriteDto
                {
                    FavoriteId = f.FavoriteId,
                    UserId = f.UserId,
                    MovieId = f.MovieId,
                    MovieTitle = f.Movie?.Title ?? "Unknown",
                    PosterUrl = f.Movie?.PosterUrl,
                    CreatedAt = f.CreatedAt
                }).ToList();

                return new ApiResponseDto<PaginatedResultDto<FavoriteDto>>
                {
                    Success = true,
                    Message = "Lấy danh sách phim yêu thích thành công",
                    Data = new PaginatedResultDto<FavoriteDto>
                    {
                        Items = favoriteDtos,
                        TotalCount = totalCount,
                        PageNumber = pageNumber,
                        PageSize = pageSize
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting favorites for user {UserId}", userId);
                return new ApiResponseDto<PaginatedResultDto<FavoriteDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy danh sách yêu thích",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 19. POST /api/favorites - Thêm phim vào yêu thích
        /// </summary>
        public async Task<ApiResponseDto<FavoriteDto>> AddFavoriteAsync(int userId, AddFavoriteDto addDto)
        {
            try
            {
                // Kiểm tra phim có tồn tại không
                var movie = await _movieRepository.GetByIdAsync(addDto.MovieId);
                if (movie == null)
                {
                    return new ApiResponseDto<FavoriteDto>
                    {
                        Success = false,
                        Message = "Không tìm thấy phim"
                    };
                }

                // Kiểm tra đã thêm vào yêu thích chưa
                var existingFavorite = await _favoriteRepository.GetFavoriteByUserAndMovieAsync(userId, addDto.MovieId);
                if (existingFavorite != null)
                {
                    return new ApiResponseDto<FavoriteDto>
                    {
                        Success = false,
                        Message = "Phim đã có trong danh sách yêu thích"
                    };
                }

                // Tạo favorite mới
                var favorite = new Favorite
                {
                    UserId = userId,
                    MovieId = addDto.MovieId,
                    CreatedAt = DateTime.UtcNow
                };

                await _favoriteRepository.AddAsync(favorite);
                await _unitOfWork.SaveChangesAsync();

                // Lấy lại để có thông tin movie
                var createdFavorite = await _favoriteRepository.GetFavoriteByUserAndMovieAsync(userId, addDto.MovieId);

                var favoriteDto = new FavoriteDto
                {
                    FavoriteId = createdFavorite!.FavoriteId,
                    UserId = createdFavorite.UserId,
                    MovieId = createdFavorite.MovieId,
                    MovieTitle = movie.Title,
                    PosterUrl = movie.PosterUrl,
                    CreatedAt = createdFavorite.CreatedAt
                };

                return new ApiResponseDto<FavoriteDto>
                {
                    Success = true,
                    Message = "Đã thêm phim vào yêu thích",
                    Data = favoriteDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding favorite for user {UserId}, movie {MovieId}", 
                    userId, addDto.MovieId);
                return new ApiResponseDto<FavoriteDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi thêm vào yêu thích",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 20. DELETE /api/favorites/{movieId} - Xóa phim khỏi yêu thích
        /// </summary>
        public async Task<ApiResponseDto<bool>> RemoveFavoriteAsync(int userId, int movieId)
        {
            try
            {
                var favorite = await _favoriteRepository.GetFavoriteByUserAndMovieAsync(userId, movieId);
                if (favorite == null)
                {
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không tìm thấy phim trong danh sách yêu thích"
                    };
                }

                // Hard delete (không cần soft delete cho favorite)
                _favoriteRepository.Delete(favorite);
                await _unitOfWork.SaveChangesAsync();

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Đã xóa phim khỏi danh sách yêu thích",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing favorite for user {UserId}, movie {MovieId}", 
                    userId, movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi xóa khỏi yêu thích",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 21. GET /api/favorites/check/{movieId} - Kiểm tra phim có trong yêu thích không
        /// </summary>
        public async Task<ApiResponseDto<bool>> CheckFavoriteAsync(int userId, int movieId)
        {
            try
            {
                var isFavorite = await _favoriteRepository.IsFavoriteAsync(userId, movieId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = isFavorite ? "Phim đã có trong yêu thích" : "Phim chưa có trong yêu thích",
                    Data = isFavorite
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking favorite for user {UserId}, movie {MovieId}", 
                    userId, movieId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi kiểm tra yêu thích",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}