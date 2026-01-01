using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IMovieGenreRepository : IGenericRepository<MovieGenre>
    {
        Task<IEnumerable<MovieGenre>> GetGenresByMovieIdAsync(int movieId);
        Task DeleteByMovieAndGenreAsync(int movieId, int genreId);
    }
}