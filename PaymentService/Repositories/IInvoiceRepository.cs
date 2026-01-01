using System.Collections.Generic;
using System.Threading.Tasks;
using PaymentService.Models;

namespace PaymentService.Repositories
{
    /// <summary>
    /// Interface repository cho Invoice
    /// </summary>
    public interface IInvoiceRepository
    {
        // ===== BASIC CRUD =====
        Task<Invoice?> GetByIdAsync(int invoiceId);
        Task<Invoice?> GetByInvoiceNumberAsync(string invoiceNumber);
        Task<Invoice?> GetByPaymentIdAsync(int paymentId);
        Task<Invoice?> GetByBookingIdAsync(int bookingId);

        // ===== QUERIES =====
        Task<List<Invoice>> GetByUserIdAsync(string userId);

        // ===== SAVE =====
        Task<Invoice> CreateAsync(Invoice invoice);
        Task<bool> UpdateAsync(Invoice invoice);
        Task<bool> SaveChangesAsync();
    }
}
