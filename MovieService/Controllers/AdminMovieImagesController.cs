using Microsoft.AspNetCore.Mvc;
using MovieService.DTOs.Common;
using MovieService.DTOs.MovieImage;
using MovieService.Services.Interfaces;
using System.Security.Claims;

namespace MovieService.Controllers
{
    [ApiController]
    public class AdminMovieImagesController : ControllerBase
    {
        private readonly IMovieImageService _movieImageService;
        private readonly ILogger<AdminMovieImagesController> _logger;

        public AdminMovieImagesController(
            IMovieImageService movieImageService,
            ILogger<AdminMovieImagesController> logger)
        {
            _movieImageService = movieImageService;
            _logger = logger;
        }

        /// <summary>
        /// API #45: Upload ảnh cho phim
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="uploadDto">Thông tin ảnh (ImageUrl, ImageType, DisplayOrder)</param>
        /// <returns>Thông tin ảnh vừa upload</returns>
        [HttpPost("api/admin/movies/{movieId}/images")]
        [ProducesResponseType(typeof(ApiResponseDto<MovieImageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieImageDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieImageDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UploadImage(
            int movieId,
            [FromBody] UploadImageDto uploadDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to upload image for movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieImageDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can upload images" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} uploading {ImageType} image for movie {MovieId}",
                userId, uploadDto.ImageType, movieId);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<MovieImageDto>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _movieImageService.UploadImageAsync(movieId, uploadDto);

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
        /// API #46: Cập nhật thông tin ảnh
        /// </summary>
        /// <param name="id">ID của ảnh</param>
        /// <param name="updateDto">Thông tin cập nhật (ImageUrl, ImageType, DisplayOrder)</param>
        /// <returns>Thông tin ảnh sau khi cập nhật</returns>
        [HttpPut("api/admin/images/{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<MovieImageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieImageDto>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponseDto<MovieImageDto>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateImage(
            int id,
            [FromBody] UpdateImageDto updateDto)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to update image {ImageId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<MovieImageDto>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can update images" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} updating image: {ImageId}", userId, id);

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponseDto<MovieImageDto>
                {
                    Success = false,
                    Message = "Invalid input data",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList()
                });
            }

            var result = await _movieImageService.UpdateImageAsync(id, updateDto);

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
        /// API #47: Xóa ảnh
        /// </summary>
        /// <param name="id">ID của ảnh cần xóa</param>
        /// <returns>Kết quả xóa</returns>
        [HttpDelete("api/admin/images/{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteImage(int id)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to delete image {ImageId}", id);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can delete images" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} deleting image: {ImageId}", userId, id);

            var result = await _movieImageService.DeleteImageAsync(id);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Lấy tất cả ảnh của phim (for debugging)
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <returns>Danh sách ảnh</returns>
        [HttpGet("api/admin/movies/{movieId}/images")]
        [ProducesResponseType(typeof(ApiResponseDto<List<MovieImageDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<List<MovieImageDto>>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetImagesByMovie(int movieId)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get images for movie {MovieId}", movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access this endpoint" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting images for movie: {MovieId}", userId, movieId);

            var result = await _movieImageService.GetImagesByMovieIdAsync(movieId);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Helper API: Lấy ảnh theo loại (Poster, Backdrop, Still)
        /// </summary>
        /// <param name="movieId">ID của phim</param>
        /// <param name="imageType">Loại ảnh (Poster, Backdrop, Still)</param>
        /// <returns>Danh sách ảnh theo loại</returns>
        [HttpGet("api/admin/movies/{movieId}/images/{imageType}")]
        [ProducesResponseType(typeof(ApiResponseDto<List<MovieImageDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponseDto<List<MovieImageDto>>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponseDto<List<MovieImageDto>>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetImagesByType(int movieId, string imageType)
        {
            // ✅ Kiểm tra role thủ công
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            if (role != "Admin")
            {
                _logger.LogWarning("Non-admin user tried to get {ImageType} images for movie {MovieId}", 
                    imageType, movieId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<List<MovieImageDto>>
                {
                    Success = false,
                    Message = "Bạn không có quyền truy cập chức năng này",
                    Errors = new List<string> { "Only Admin can access this endpoint" }
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("Admin {UserId} getting {ImageType} images for movie: {MovieId}",
                userId, imageType, movieId);

            var result = await _movieImageService.GetImagesByTypeAsync(movieId, imageType);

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
    }
}