using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.MovieGenre;

namespace MovieService.Services.Interfaces
{
    public interface IMovieGenreService
    {
        Task<ApiResponseDto<bool>> AddGenresToMovieAsync(int movieId, AddMovieGenreDto addDto);
        Task<ApiResponseDto<bool>> RemoveGenreFromMovieAsync(int movieId, int genreId);
        Task<ApiResponseDto<List<int>>> GetGenreIdsByMovieAsync(int movieId);
    }
}