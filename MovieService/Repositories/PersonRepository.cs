using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MovieService.Data;
using MovieService.Models;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class PersonRepository : GenericRepository<Person>, IPersonRepository
    {
        public PersonRepository(MovieDbContext context) : base(context) { }

        public async Task<Person?> GetPersonDetailAsync(int personId)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(p => p.MoviePersons)
                    .ThenInclude(mp => mp.Movie)
                        .ThenInclude(m => m.MovieGenres)
                            .ThenInclude(mg => mg.Genre)
                .FirstOrDefaultAsync(p => p.PersonId == personId);
        }

        public async Task<(IEnumerable<Person> Persons, int TotalCount)> GetPersonsAsync(
            string? search,
            string? nationality,
            string? role,
            int pageNumber,
            int pageSize)
        {
            var query = _dbSet.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.Contains(search));
            }

            if (!string.IsNullOrEmpty(nationality))
            {
                query = query.Where(p => p.Nationality == nationality);
            }

            if (!string.IsNullOrEmpty(role))
            {
                query = query.Where(p => p.MoviePersons.Any(mp => mp.Role == role));
            }

            var totalCount = await query.CountAsync();

            var persons = await query
                .OrderBy(p => p.Name)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (persons, totalCount);
        }
        public async Task<Person?> GetPersonIncludingDeletedAsync(int personId)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.PersonId == personId);
        }

        public async Task<IEnumerable<Person>> GetDeletedPersonsAsync()
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .Where(p => p.IsDeleted)
                .OrderByDescending(p => p.UpdatedAt)
                .ToListAsync();
        }
    }
}