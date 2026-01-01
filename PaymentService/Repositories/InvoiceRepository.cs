using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Repositories
{
    /// <summary>
    /// Implementation của IInvoiceRepository sử dụng Entity Framework Core
    /// </summary>
    public class InvoiceRepository : IInvoiceRepository
    {
        private readonly PaymentDbContext _context;
        private readonly ILogger<InvoiceRepository> _logger;

        public InvoiceRepository(
            PaymentDbContext context,
            ILogger<InvoiceRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===== BASIC CRUD =====

        public async Task<Invoice?> GetByIdAsync(int invoiceId)
        {
            return await _context.Invoices
                .Include(i => i.Payment)
                .FirstOrDefaultAsync(i => i.InvoiceId == invoiceId);
        }

        public async Task<Invoice?> GetByInvoiceNumberAsync(string invoiceNumber)
        {
            return await _context.Invoices
                .Include(i => i.Payment)
                .FirstOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber);
        }

        public async Task<Invoice?> GetByPaymentIdAsync(int paymentId)
        {
            return await _context.Invoices
                .Include(i => i.Payment)
                .FirstOrDefaultAsync(i => i.PaymentId == paymentId);
        }

        public async Task<Invoice?> GetByBookingIdAsync(int bookingId)
        {
            return await _context.Invoices
                .Include(i => i.Payment)
                .FirstOrDefaultAsync(i => i.BookingId == bookingId);
        }

        // ===== QUERIES =====

        public async Task<List<Invoice>> GetByUserIdAsync(string userId)
        {
            return await _context.Invoices
                .Include(i => i.Payment)
                .Where(i => i.UserId == userId)
                .OrderByDescending(i => i.InvoiceDate)
                .ToListAsync();
        }

        // ===== SAVE =====

        public async Task<Invoice> CreateAsync(Invoice invoice)
        {
            await _context.Invoices.AddAsync(invoice);
            return invoice;
        }

        public async Task<bool> UpdateAsync(Invoice invoice)
        {
            _context.Invoices.Update(invoice);
            return true;
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
