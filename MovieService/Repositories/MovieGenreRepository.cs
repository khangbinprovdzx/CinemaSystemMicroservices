using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class MovieGenreRepository : GenericRepository<MovieGenre>, IMovieGenreRepository
    {
        public MovieGenreRepository(MovieDbContext context) : base(context) { }

        public async Task<IEnumerable<MovieGenre>> GetGenresByMovieIdAsync(int movieId)
        {
            return await _dbSet
                .Include(mg => mg.Genre)
                .Where(mg => mg.MovieId == movieId)
                .ToListAsync();
        }

        public async Task DeleteByMovieAndGenreAsync(int movieId, int genreId)
        {
            var movieGenre = await _dbSet
                .FirstOrDefaultAsync(mg => mg.MovieId == movieId && mg.GenreId == genreId);
            
            if (movieGenre != null)
            {
                _dbSet.Remove(movieGenre);
            }
        }
    }
}