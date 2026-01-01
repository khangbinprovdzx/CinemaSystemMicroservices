using System;
using System.Threading.Tasks;

namespace BookingService.Repositories.Interface
{
    public interface IUnitOfWork : IDisposable
    {
        // Repository properties
        IBookingRepository Bookings { get; }
        IBookingDetailRepository BookingDetails { get; }
        ITicketRepository Tickets { get; }
        IPaymentHistoryRepository PaymentHistories { get; }

        // Transaction management
        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}