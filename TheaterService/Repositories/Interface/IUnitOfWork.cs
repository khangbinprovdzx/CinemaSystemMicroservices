using System;
using System.Threading.Tasks;

namespace TheaterService.Repositories.Interface
{
    public interface IUnitOfWork : IDisposable
    {
        ICinemaRepository Cinemas { get; }
        IRoomRepository Rooms { get; }
        ISeatTemplateRepository SeatTemplates { get; }
        ISeatTypeRepository SeatTypes { get; }
        
        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}