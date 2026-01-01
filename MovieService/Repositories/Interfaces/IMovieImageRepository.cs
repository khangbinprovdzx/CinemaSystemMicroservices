using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IMovieImageRepository : IGenericRepository<MovieImage>
    {
        Task<IEnumerable<MovieImage>> GetImagesByMovieIdAsync(int movieId);
        Task<IEnumerable<MovieImage>> GetImagesByTypeAsync(int movieId, string imageType);
    }
}