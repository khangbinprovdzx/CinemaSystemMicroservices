using System;
using System.Threading.Tasks;

namespace ShowtimeService.Repositories.Interface
{
    public interface IUnitOfWork : IDisposable
    {
        IShowtimeRepository Showtimes { get; }
        IShowtimeSeatRepository ShowtimeSeats { get; }

        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}