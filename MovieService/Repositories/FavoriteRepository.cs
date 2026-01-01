using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class FavoriteRepository : GenericRepository<Favorite>, IFavoriteRepository
    {
        public FavoriteRepository(MovieDbContext context) : base(context) { }

        public async Task<Favorite?> GetFavoriteByUserAndMovieAsync(int userId, int movieId)
        {
            return await _dbSet
                .FirstOrDefaultAsync(f => f.UserId == userId && f.MovieId == movieId);
        }

        public async Task<(IEnumerable<Favorite> Favorites, int TotalCount)> GetFavoritesByUserAsync(
            int userId, 
            int pageNumber, 
            int pageSize)
        {
            var query = _dbSet
                .Include(f => f.Movie)
                    .ThenInclude(m => m.MovieGenres)
                        .ThenInclude(mg => mg.Genre)
                .Where(f => f.UserId == userId);

            var totalCount = await query.CountAsync();

            var favorites = await query
                .OrderByDescending(f => f.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (favorites, totalCount);
        }

        public async Task<bool> IsFavoriteAsync(int userId, int movieId)
        {
            return await _dbSet
                .AnyAsync(f => f.UserId == userId && f.MovieId == movieId);
        }
    }
}