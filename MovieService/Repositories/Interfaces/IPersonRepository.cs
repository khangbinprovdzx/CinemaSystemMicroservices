using System.Collections.Generic;
using System.Threading.Tasks;
using MovieService.Models;

namespace MovieService.Repositories.Interfaces
{
    public interface IPersonRepository : IGenericRepository<Person>
    {
        Task<Person?> GetPersonDetailAsync(int personId);
        Task<(IEnumerable<Person> Persons, int TotalCount)> GetPersonsAsync(
            string? search,
            string? nationality,
            string? role,
            int pageNumber,
            int pageSize);
        Task<IEnumerable<Person>> GetDeletedPersonsAsync();
        Task<Person?> GetPersonIncludingDeletedAsync(int personId);
    }
}