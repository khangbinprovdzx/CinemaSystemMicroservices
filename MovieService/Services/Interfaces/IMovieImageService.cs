using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.MovieImage;

namespace MovieService.Services.Interfaces
{
    public interface IMovieImageService
    {
        // Customer APIs
        Task<ApiResponseDto<List<MovieImageDto>>> GetImagesByMovieIdAsync(int movieId);
        Task<ApiResponseDto<List<MovieImageDto>>> GetImagesByTypeAsync(int movieId, string imageType);
        
        // Admin APIs
        Task<ApiResponseDto<MovieImageDto>> UploadImageAsync(int movieId, UploadImageDto uploadDto);
        Task<ApiResponseDto<MovieImageDto>> UpdateImageAsync(int imageId, UpdateImageDto updateDto);
        Task<ApiResponseDto<bool>> DeleteImageAsync(int imageId);
    }
}