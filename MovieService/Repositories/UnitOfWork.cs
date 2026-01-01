using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using MovieService.Data;
using MovieService.Repositories.Interfaces;

namespace MovieService.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly MovieDbContext _context;
        private IDbContextTransaction? _transaction;

        // Repository instances
        private IMovieRepository? _movieRepository;
        private IGenreRepository? _genreRepository;
        private IPersonRepository? _personRepository;
        private IReviewRepository? _reviewRepository;
        private IMovieImageRepository? _movieImageRepository;
        private IFavoriteRepository? _favoriteRepository;
        private IMovieGenreRepository? _movieGenreRepository;
        private IMoviePersonRepository? _moviePersonRepository;

        public UnitOfWork(MovieDbContext context)
        {
            _context = context;
        }

        public IMovieRepository Movies
        {
            get
            {
                _movieRepository ??= new MovieRepository(_context);
                return _movieRepository;
            }
        }

        public IGenreRepository Genres
        {
            get
            {
                _genreRepository ??= new GenreRepository(_context);
                return _genreRepository;
            }
        }

        public IPersonRepository Persons
        {
            get
            {
                _personRepository ??= new PersonRepository(_context);
                return _personRepository;
            }
        }

        public IReviewRepository Reviews
        {
            get
            {
                _reviewRepository ??= new ReviewRepository(_context);
                return _reviewRepository;
            }
        }

        public IMovieImageRepository MovieImages
        {
            get
            {
                _movieImageRepository ??= new MovieImageRepository(_context);
                return _movieImageRepository;
            }
        }

        public IFavoriteRepository Favorites
        {
            get
            {
                _favoriteRepository ??= new FavoriteRepository(_context);
                return _favoriteRepository;
            }
        }

        public IMovieGenreRepository MovieGenres
        {
            get
            {
                _movieGenreRepository ??= new MovieGenreRepository(_context);
                return _movieGenreRepository;
            }
        }

        public IMoviePersonRepository MoviePersons
        {
            get
            {
                _moviePersonRepository ??= new MoviePersonRepository(_context);
                return _moviePersonRepository;
            }
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                
                if (_transaction != null)
                {
                    await _transaction.CommitAsync();
                }
            }
            catch
            {
                await RollbackTransactionAsync();
                throw;
            }
            finally
            {
                if (_transaction != null)
                {
                    await _transaction.DisposeAsync();
                    _transaction = null;
                }
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
    }
}