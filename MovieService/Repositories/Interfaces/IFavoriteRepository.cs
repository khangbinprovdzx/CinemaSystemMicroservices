using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IFavoriteRepository : IGenericRepository<Favorite>
    {
        Task<Favorite?> GetFavoriteByUserAndMovieAsync(int userId, int movieId);
        Task<(IEnumerable<Favorite> Favorites, int TotalCount)> GetFavoritesByUserAsync(int userId, int pageNumber, int pageSize);
        Task<bool> IsFavoriteAsync(int userId, int movieId);
    }
}