using System;
using System.Threading.Tasks;

namespace MovieService.Repositories.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IMovieRepository Movies { get; }
        IGenreRepository Genres { get; }
        IPersonRepository Persons { get; }
        IReviewRepository Reviews { get; }
        IMovieImageRepository MovieImages { get; }
        IFavoriteRepository Favorites { get; }
        IMovieGenreRepository MovieGenres { get; }
        IMoviePersonRepository MoviePersons { get; }
        
        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}