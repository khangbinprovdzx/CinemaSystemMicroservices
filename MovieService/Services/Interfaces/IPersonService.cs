using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.Person;

namespace MovieService.Services.Interfaces
{
    public interface IPersonService
    {
        // Customer APIs
        Task<ApiResponseDto<PaginatedResultDto<PersonDto>>> GetPersonsAsync(PersonFilterDto filter);
        Task<ApiResponseDto<PersonDetailDto>> GetPersonByIdAsync(int personId);
        Task<ApiResponseDto<PaginatedResultDto<PersonMovieDto>>> GetMoviesByPersonAsync(int personId, int pageNumber, int pageSize);
        
        // Admin APIs
        Task<ApiResponseDto<PersonDetailDto>> CreatePersonAsync(CreatePersonDto createDto);
        Task<ApiResponseDto<PersonDetailDto>> UpdatePersonAsync(int personId, UpdatePersonDto updateDto);
        Task<ApiResponseDto<bool>> DeletePersonAsync(int personId);
        Task<ApiResponseDto<PersonDetailDto>> RestorePersonAsync(int personId);
    }
}