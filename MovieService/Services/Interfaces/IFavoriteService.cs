using System.Threading.Tasks;
using MovieService.DTOs.Common;
using MovieService.DTOs.Favorite;

namespace MovieService.Services.Interfaces
{
    public interface IFavoriteService
    {
        Task<ApiResponseDto<PaginatedResultDto<FavoriteDto>>> GetFavoritesByUserAsync(int userId, int pageNumber, int pageSize);
        Task<ApiResponseDto<FavoriteDto>> AddFavoriteAsync(int userId, AddFavoriteDto addDto);
        Task<ApiResponseDto<bool>> RemoveFavoriteAsync(int userId, int movieId);
        Task<ApiResponseDto<bool>> CheckFavoriteAsync(int userId, int movieId);
    }
}