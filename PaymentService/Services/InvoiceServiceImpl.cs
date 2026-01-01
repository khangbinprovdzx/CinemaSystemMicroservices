using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PaymentService.Models;
using PaymentService.Repositories;

namespace PaymentService.Services
{
    /// <summary>
    /// Implementation của IInvoiceService
    /// ✅ Tạo, truy xuất và sinh số hóa đơn
    /// </summary>
    public class InvoiceServiceImpl : IInvoiceService
    {
        private readonly IInvoiceRepository _invoiceRepo;
        private readonly ILogger<InvoiceServiceImpl> _logger;

        public InvoiceServiceImpl(
            IInvoiceRepository invoiceRepo,
            ILogger<InvoiceServiceImpl> logger)
        {
            _invoiceRepo = invoiceRepo;
            _logger = logger;
        }

        /// <summary>
        /// Tạo invoice từ payment
        /// </summary>
        public async Task<Invoice> CreateInvoiceAsync(Payment payment)
        {
            try
            {
                _logger.LogInformation(
                    "📄 Creating invoice for PaymentId={PaymentId}, BookingId={BookingId}",
                    payment.PaymentId, payment.BookingId);

                // Check if invoice already exists
                var existingInvoice = await _invoiceRepo.GetByPaymentIdAsync(payment.PaymentId);
                if (existingInvoice != null)
                {
                    _logger.LogWarning(
                        "⚠️ Invoice already exists: InvoiceId={InvoiceId}",
                        existingInvoice.InvoiceId);
                    return existingInvoice;
                }

                // Create new invoice
                var invoice = new Invoice
                {
                    PaymentId = payment.PaymentId,
                    BookingId = payment.BookingId,
                    UserId = payment.UserId,
                    UserEmail = payment.UserEmail,
                    UserFullName = payment.UserFullName,
                    UserPhoneNumber = payment.UserPhoneNumber ?? "",
                    TotalAmount = payment.Amount,
                    PaymentMethod = payment.PaymentMethod,
                    TransactionCode = payment.TransactionCode,
                    InvoiceNumber = GenerateInvoiceNumber(),
                    InvoiceDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,

                    // ===== MOVIE INFO PLACEHOLDER =====
                    MovieTitle = payment.MovieTitle ?? "Unknown Movie",
                    CinemaName = payment.CinemaName ?? "Unknown Cinema",
                    RoomName = payment.RoomName ?? "Unknown Room",
                    ShowDate = payment.ShowDate != default ? payment.ShowDate : DateTime.UtcNow,
                    TotalSeats = payment.TotalSeats,
                    SeatLabels = payment.SeatLabels ?? ""
                };

                await _invoiceRepo.CreateAsync(invoice);
                await _invoiceRepo.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Invoice created: InvoiceId={InvoiceId}, InvoiceNumber={InvoiceNumber}",
                    invoice.InvoiceId, invoice.InvoiceNumber);

                return invoice;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error creating invoice");
                throw;
            }
        }

        public async Task<Invoice?> GetInvoiceByPaymentIdAsync(int paymentId)
        {
            return await _invoiceRepo.GetByPaymentIdAsync(paymentId);
        }

        public async Task<Invoice?> GetInvoiceByBookingIdAsync(int bookingId)
        {
            return await _invoiceRepo.GetByBookingIdAsync(bookingId);
        }

        /// <summary>
        /// Generate unique invoice number: INV-20250115-1234
        /// </summary>
        public string GenerateInvoiceNumber()
        {
            var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
            var randomPart = new Random().Next(1000, 9999); // 4 chữ số ngẫu nhiên
            return $"INV-{datePart}-{randomPart}";
        }
    }
}
