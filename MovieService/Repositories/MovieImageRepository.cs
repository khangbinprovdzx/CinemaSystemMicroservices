using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class MovieImageRepository : GenericRepository<MovieImage>, IMovieImageRepository
    {
        public MovieImageRepository(MovieDbContext context) : base(context) { }

        public async Task<IEnumerable<MovieImage>> GetImagesByMovieIdAsync(int movieId)
        {
            return await _dbSet
                .Where(mi => mi.MovieId == movieId)
                .OrderBy(mi => mi.DisplayOrder)
                .ToListAsync();
        }

        public async Task<IEnumerable<MovieImage>> GetImagesByTypeAsync(int movieId, string imageType)
        {
            return await _dbSet
                .Where(mi => mi.MovieId == movieId && mi.ImageType == imageType)
                .OrderBy(mi => mi.DisplayOrder)
                .ToListAsync();
        }
    }
}