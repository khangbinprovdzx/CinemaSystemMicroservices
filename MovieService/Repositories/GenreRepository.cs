using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class GenreRepository : GenericRepository<Genre>, IGenreRepository
    {
        public GenreRepository(MovieDbContext context) : base(context) { }

        public async Task<Genre?> GetGenreByNameAsync(string name)
        {
            return await _dbSet.FirstOrDefaultAsync(g => g.Name == name);
        }

        public async Task<IEnumerable<Genre>> GetGenresWithMovieCountAsync()
        {
            return await _dbSet
                .Include(g => g.MovieGenres)
                .Select(g => new Genre
                {
                    GenreId = g.GenreId,
                    Name = g.Name,
                    Description = g.Description,
                    MovieGenres = g.MovieGenres
                })
                .ToListAsync();
        }
        
        /// <summary>
        /// Đếm tổng số thể loại
        /// </summary>
        public async Task<int> CountGenresAsync()
        {
            return await _dbSet.CountAsync();
        }
    }
}
