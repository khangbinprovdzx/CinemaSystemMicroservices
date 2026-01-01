using System.Threading.Tasks;
using PaymentService.Models;

namespace PaymentService.Services
{
    /// <summary>
    /// Service quản lý Invoice
    /// ✅ Tạo, truy xuất và sinh số hóa đơn từ Payment
    /// </summary>
    public interface IInvoiceService
    {
        /// <summary>
        /// Tạo một invoice mới từ payment
        /// </summary>
        /// <param name="payment">Đối tượng Payment</param>
        /// <returns>Invoice vừa tạo</returns>
        Task<Invoice> CreateInvoiceAsync(Payment payment);

        /// <summary>
        /// Lấy invoice theo PaymentId
        /// </summary>
        /// <param name="paymentId">ID của Payment</param>
        /// <returns>Invoice nếu tồn tại, null nếu không</returns>
        Task<Invoice?> GetInvoiceByPaymentIdAsync(int paymentId);

        /// <summary>
        /// Lấy invoice theo BookingId
        /// </summary>
        /// <param name="bookingId">ID của Booking</param>
        /// <returns>Invoice nếu tồn tại, null nếu không</returns>
        Task<Invoice?> GetInvoiceByBookingIdAsync(int bookingId);

        /// <summary>
        /// Sinh số hóa đơn tự động (unique)
        /// </summary>
        /// <returns>Số hóa đơn dạng string</returns>
        string GenerateInvoiceNumber();
    }
}
