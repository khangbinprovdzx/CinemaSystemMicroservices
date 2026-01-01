using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IGenreRepository : IGenericRepository<Genre>
    {
        Task<Genre?> GetGenreByNameAsync(string name);
        Task<IEnumerable<Genre>> GetGenresWithMovieCountAsync();
        Task<int> CountGenresAsync();
    }
}