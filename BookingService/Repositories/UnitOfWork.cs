using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using BookingService.Data;
using BookingService.Repositories.Interface;

namespace BookingService.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly BookingDbContext _context;
        private readonly ILoggerFactory _loggerFactory; // ✅ THÊM
        private IDbContextTransaction? _transaction;

        // Repository instances
        private IBookingRepository? _bookingRepository;
        private IBookingDetailRepository? _bookingDetailRepository;
        private ITicketRepository? _ticketRepository;
        private IPaymentHistoryRepository? _paymentHistoryRepository;

        // ✅ UPDATED: Thêm ILoggerFactory parameter
        public UnitOfWork(
            BookingDbContext context,
            ILoggerFactory loggerFactory)
        {
            _context = context;
            _loggerFactory = loggerFactory;
        }

        public IBookingRepository Bookings
        {
            get
            {
                // ✅ FIXED: Truyền logger vào constructor
                _bookingRepository ??= new BookingRepository(
                    _context,
                    _loggerFactory.CreateLogger<BookingRepository>());
                return _bookingRepository;
            }
        }

        public IBookingDetailRepository BookingDetails
        {
            get
            {
                _bookingDetailRepository ??= new BookingDetailRepository(
                    _context,
                    _loggerFactory.CreateLogger<BookingDetailRepository>());
                return _bookingDetailRepository;
            }
        }

        public ITicketRepository Tickets
        {
            get
            {
                _ticketRepository ??= new TicketRepository(
                    _context,
                    _loggerFactory.CreateLogger<TicketRepository>());
                return _ticketRepository;
            }
        }

        public IPaymentHistoryRepository PaymentHistories
        {
            get
            {
                _paymentHistoryRepository ??= new PaymentHistoryRepository(
                    _context,
                    _loggerFactory.CreateLogger<PaymentHistoryRepository>());
                return _paymentHistoryRepository;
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