using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using ShowtimeService.Data;
using ShowtimeService.Repositories.Interface;

namespace ShowtimeService.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ShowtimeDbContext _context;
        private IDbContextTransaction? _transaction;

        // Repository instances
        private IShowtimeRepository? _showtimeRepository;
        private IShowtimeSeatRepository? _showtimeSeatRepository;

        public UnitOfWork(ShowtimeDbContext context)
        {
            _context = context;
        }

        public IShowtimeRepository Showtimes
        {
            get
            {
                _showtimeRepository ??= new ShowtimeRepository(_context);
                return _showtimeRepository;
            }
        }

        public IShowtimeSeatRepository ShowtimeSeats
        {
            get
            {
                _showtimeSeatRepository ??= new ShowtimeSeatRepository(_context);
                return _showtimeSeatRepository;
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