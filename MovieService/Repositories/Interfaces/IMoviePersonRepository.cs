using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IMoviePersonRepository : IGenericRepository<MoviePerson>
    {
        Task<IEnumerable<MoviePerson>> GetPersonsByMovieIdAsync(int movieId);
        Task<IEnumerable<MoviePerson>> GetMoviesByPersonIdAsync(int personId);
        Task<MoviePerson?> GetMoviePersonAsync(int movieId, int personId, string role);
        Task DeleteByMovieAndPersonAsync(int movieId, int personId, string role);
    }
}