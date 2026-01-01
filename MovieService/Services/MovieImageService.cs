using MovieService.DTOs.Common;
using MovieService.DTOs.MovieImage;
using MovieService.Models;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace MovieService.Services
{
    public class MovieImageService : IMovieImageService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<MovieImageService> _logger;

        public MovieImageService(
            IUnitOfWork unitOfWork,
            ILogger<MovieImageService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        #region Customer APIs

        /// <summary>
        /// Customer API: Lấy tất cả ảnh của phim
        /// </summary>
        public async Task<ApiResponseDto<List<MovieImageDto>>> GetImagesByMovieIdAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("Getting images for movie: {MovieId}", movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<List<MovieImageDto>>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                var images = await _unitOfWork.MovieImages.GetImagesByMovieIdAsync(movieId);

                var imageDtos = images.Select(img => new MovieImageDto
                {
                    ImageId = img.ImageId,
                    MovieId = img.MovieId,
                    ImageUrl = img.ImageUrl,
                    ImageType = img.ImageType,
                    DisplayOrder = img.DisplayOrder
                }).ToList();

                _logger.LogInformation("Retrieved {Count} images for movie: {MovieId}", imageDtos.Count, movieId);

                return new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = true,
                    Message = "Images retrieved successfully",
                    Data = imageDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting images for movie: {MovieId}", movieId);
                return new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving images",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// Customer API: Lấy ảnh theo loại (Poster, Backdrop, Still)
        /// </summary>
        public async Task<ApiResponseDto<List<MovieImageDto>>> GetImagesByTypeAsync(int movieId, string imageType)
        {
            try
            {
                _logger.LogInformation("Getting {ImageType} images for movie: {MovieId}", imageType, movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<List<MovieImageDto>>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Validate image type
                var validTypes = new[] { "Poster", "Backdrop", "Still" };
                if (!validTypes.Contains(imageType))
                {
                    _logger.LogWarning("Invalid image type: {ImageType}", imageType);
                    return new ApiResponseDto<List<MovieImageDto>>
                    {
                        Success = false,
                        Message = "Invalid image type",
                        Errors = new List<string> 
                        { 
                            $"Image type must be one of: {string.Join(", ", validTypes)}" 
                        }
                    };
                }

                var images = await _unitOfWork.MovieImages.GetImagesByTypeAsync(movieId, imageType);

                var imageDtos = images.Select(img => new MovieImageDto
                {
                    ImageId = img.ImageId,
                    MovieId = img.MovieId,
                    ImageUrl = img.ImageUrl,
                    ImageType = img.ImageType,
                    DisplayOrder = img.DisplayOrder
                }).ToList();

                _logger.LogInformation("Retrieved {Count} {ImageType} images for movie: {MovieId}", 
                    imageDtos.Count, imageType, movieId);

                return new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = true,
                    Message = $"{imageType} images retrieved successfully",
                    Data = imageDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting {ImageType} images for movie: {MovieId}", imageType, movieId);
                return new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving images",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion

        #region Admin APIs

        /// <summary>
        /// API #45: Upload ảnh cho phim
        /// </summary>
        public async Task<ApiResponseDto<MovieImageDto>> UploadImageAsync(int movieId, UploadImageDto uploadDto)
        {
            try
            {
                _logger.LogInformation("Uploading {ImageType} image for movie: {MovieId}", 
                    uploadDto.ImageType, movieId);

                // Kiểm tra phim có tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(movieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return new ApiResponseDto<MovieImageDto>
                    {
                        Success = false,
                        Message = "Movie not found",
                        Errors = new List<string> { $"Movie with ID {movieId} does not exist" }
                    };
                }

                // Tạo MovieImage mới
                var movieImage = new MovieImage
                {
                    MovieId = movieId,
                    ImageUrl = uploadDto.ImageUrl,
                    ImageType = uploadDto.ImageType,
                    DisplayOrder = uploadDto.DisplayOrder,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.MovieImages.AddAsync(movieImage);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully uploaded image {ImageId} for movie {MovieId}", 
                    movieImage.ImageId, movieId);

                var imageDto = new MovieImageDto
                {
                    ImageId = movieImage.ImageId,
                    MovieId = movieImage.MovieId,
                    ImageUrl = movieImage.ImageUrl,
                    ImageType = movieImage.ImageType,
                    DisplayOrder = movieImage.DisplayOrder
                };

                return new ApiResponseDto<MovieImageDto>
                {
                    Success = true,
                    Message = "Image uploaded successfully",
                    Data = imageDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading image for movie: {MovieId}", movieId);
                return new ApiResponseDto<MovieImageDto>
                {
                    Success = false,
                    Message = "An error occurred while uploading image",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #46: Cập nhật thông tin ảnh
        /// </summary>
        public async Task<ApiResponseDto<MovieImageDto>> UpdateImageAsync(int imageId, UpdateImageDto updateDto)
        {
            try
            {
                _logger.LogInformation("Updating image: {ImageId}", imageId);

                // Kiểm tra image có tồn tại không
                var image = await _unitOfWork.MovieImages.GetByIdAsync(imageId);
                if (image == null)
                {
                    _logger.LogWarning("Image not found: {ImageId}", imageId);
                    return new ApiResponseDto<MovieImageDto>
                    {
                        Success = false,
                        Message = "Image not found",
                        Errors = new List<string> { $"Image with ID {imageId} does not exist" }
                    };
                }

                // Kiểm tra phim của ảnh có còn tồn tại không
                var movie = await _unitOfWork.Movies.GetByIdAsync(image.MovieId);
                if (movie == null || movie.IsDeleted)
                {
                    _logger.LogWarning("Movie not found for image: {ImageId}", imageId);
                    return new ApiResponseDto<MovieImageDto>
                    {
                        Success = false,
                        Message = "Associated movie not found",
                        Errors = new List<string> { "The movie associated with this image no longer exists" }
                    };
                }

                // Cập nhật các trường nếu có giá trị mới
                if (!string.IsNullOrWhiteSpace(updateDto.ImageUrl))
                {
                    image.ImageUrl = updateDto.ImageUrl;
                }

                if (!string.IsNullOrWhiteSpace(updateDto.ImageType))
                {
                    image.ImageType = updateDto.ImageType;
                }

                if (updateDto.DisplayOrder.HasValue)
                {
                    image.DisplayOrder = updateDto.DisplayOrder.Value;
                }

                _unitOfWork.MovieImages.Update(image);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully updated image: {ImageId}", imageId);

                var imageDto = new MovieImageDto
                {
                    ImageId = image.ImageId,
                    MovieId = image.MovieId,
                    ImageUrl = image.ImageUrl,
                    ImageType = image.ImageType,
                    DisplayOrder = image.DisplayOrder
                };

                return new ApiResponseDto<MovieImageDto>
                {
                    Success = true,
                    Message = "Image updated successfully",
                    Data = imageDto
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating image: {ImageId}", imageId);
                return new ApiResponseDto<MovieImageDto>
                {
                    Success = false,
                    Message = "An error occurred while updating image",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// API #47: Xóa ảnh
        /// </summary>
        public async Task<ApiResponseDto<bool>> DeleteImageAsync(int imageId)
        {
            try
            {
                _logger.LogInformation("Deleting image: {ImageId}", imageId);

                // Kiểm tra image có tồn tại không
                var image = await _unitOfWork.MovieImages.GetByIdAsync(imageId);
                if (image == null)
                {
                    _logger.LogWarning("Image not found: {ImageId}", imageId);
                    return new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Image not found",
                        Errors = new List<string> { $"Image with ID {imageId} does not exist" }
                    };
                }

                // Xóa ảnh
                _unitOfWork.MovieImages.Delete(image);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully deleted image: {ImageId}", imageId);

                return new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = "Image deleted successfully",
                    Data = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting image: {ImageId}", imageId);
                return new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "An error occurred while deleting image",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        #endregion
    }
}