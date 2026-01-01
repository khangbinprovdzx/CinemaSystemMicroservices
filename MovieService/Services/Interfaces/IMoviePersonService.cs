using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.MoviePerson;

namespace MovieService.Services.Interfaces
{
    public interface IMoviePersonService
    {
        Task<ApiResponseDto<List<MoviePersonDto>>> GetPersonsByMovieAsync(int movieId);
        Task<ApiResponseDto<MoviePersonDto>> AddPersonToMovieAsync(int movieId, AddMoviePersonDto addDto);
        Task<ApiResponseDto<MoviePersonDto>> UpdateMoviePersonAsync(int movieId, int personId, UpdateMoviePersonDto updateDto);
        Task<ApiResponseDto<bool>> RemovePersonFromMovieAsync(int movieId, int personId, string role);
    }
}