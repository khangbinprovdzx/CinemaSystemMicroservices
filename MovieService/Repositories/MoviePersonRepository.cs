using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class MoviePersonRepository : GenericRepository<MoviePerson>, IMoviePersonRepository
    {
        public MoviePersonRepository(MovieDbContext context) : base(context) { }

        public async Task<IEnumerable<MoviePerson>> GetPersonsByMovieIdAsync(int movieId)
        {
            return await _dbSet
                .Include(mp => mp.Person)
                .Where(mp => mp.MovieId == movieId)
                .OrderBy(mp => mp.DisplayOrder)
                .ToListAsync();
        }

        public async Task<IEnumerable<MoviePerson>> GetMoviesByPersonIdAsync(int personId)
        {
            return await _dbSet
                .Include(mp => mp.Movie)
                    .ThenInclude(m => m.MovieGenres)
                        .ThenInclude(mg => mg.Genre)
                .Where(mp => mp.PersonId == personId)
                .OrderByDescending(mp => mp.Movie.ReleaseDate)
                .ToListAsync();
        }

        public async Task<MoviePerson?> GetMoviePersonAsync(int movieId, int personId, string role)
        {
            return await _dbSet
                .Include(mp => mp.Person)
                .Include(mp => mp.Movie)
                .FirstOrDefaultAsync(mp => mp.MovieId == movieId && mp.PersonId == personId && mp.Role == role);
        }

        public async Task DeleteByMovieAndPersonAsync(int movieId, int personId, string role)
        {
            var moviePerson = await _dbSet
                .FirstOrDefaultAsync(mp => mp.MovieId == movieId && mp.PersonId == personId && mp.Role == role);
            
            if (moviePerson != null)
            {
                _dbSet.Remove(moviePerson);
            }
        }
    }
}