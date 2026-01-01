using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.Genre;
using MovieService.DTOs.Movie;

namespace MovieService.Services.Interfaces
{
    public interface IGenreService
    {
        // Customer APIs
        Task<ApiResponseDto<List<GenreDto>>> GetAllGenresAsync();
        Task<ApiResponseDto<GenreDto>> GetGenreByIdAsync(int genreId);
        Task<ApiResponseDto<PaginatedResultDto<MovieListDto>>> GetMoviesByGenreAsync(int genreId, int pageNumber, int pageSize);
        
        // Admin APIs
        Task<ApiResponseDto<GenreDto>> CreateGenreAsync(CreateGenreDto createDto);
        Task<ApiResponseDto<GenreDto>> UpdateGenreAsync(int genreId, UpdateGenreDto updateDto);
        Task<ApiResponseDto<bool>> DeleteGenreAsync(int genreId);
    }
}