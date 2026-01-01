using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using TheaterService.Data;
using TheaterService.Repositories.Interface;

namespace TheaterService.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly TheaterDbContext _context;
        private IDbContextTransaction? _transaction;

        // Repository instances
        private ICinemaRepository? _cinemaRepository;
        private IRoomRepository? _roomRepository;
        private ISeatTemplateRepository? _seatTemplateRepository;
        private ISeatTypeRepository? _seatTypeRepository;

        public UnitOfWork(TheaterDbContext context)
        {
            _context = context;
        }

        public ICinemaRepository Cinemas
        {
            get
            {
                _cinemaRepository ??= new CinemaRepository(_context);
                return _cinemaRepository;
            }
        }

        public IRoomRepository Rooms
        {
            get
            {
                _roomRepository ??= new RoomRepository(_context);
                return _roomRepository;
            }
        }

        public ISeatTemplateRepository SeatTemplates
        {
            get
            {
                _seatTemplateRepository ??= new SeatTemplateRepository(_context);
                return _seatTemplateRepository;
            }
        }

        public ISeatTypeRepository SeatTypes
        {
            get
            {
                _seatTypeRepository ??= new SeatTypeRepository(_context);
                return _seatTypeRepository;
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
