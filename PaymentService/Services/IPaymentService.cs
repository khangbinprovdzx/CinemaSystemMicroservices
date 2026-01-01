using System.Threading.Tasks;
using PaymentService.DTOs.Common;
using PaymentService.DTOs.Request;
using PaymentService.DTOs.Response;
using PaymentService.Events.Messages;
using PaymentService.Models;

namespace PaymentService.Services
{
    /// <summary>
    /// Interface service cho xử lý Payment
    /// </summary>
    public interface IPaymentService
    {
        /// <summary>
        /// Xử lý payment request từ BookingService
        /// </summary>
        Task<Payment> ProcessPaymentRequestAsync(PaymentRequestedEvent request);

        /// <summary>
        /// Xác nhận thanh toán thành công (dùng cho Cash/Manual)
        /// </summary>
        Task<bool> ConfirmPaymentAsync(int paymentId);

        /// <summary>
        /// Đánh dấu payment thất bại
        /// </summary>
        Task<bool> FailPaymentAsync(int paymentId, string reason, string? errorCode = null);

        /// <summary>
        /// Lấy payment theo ID
        /// </summary>
        Task<Payment?> GetPaymentByIdAsync(int paymentId);

        /// <summary>
        /// Lấy payment theo BookingId
        /// </summary>
        Task<Payment?> GetPaymentByBookingIdAsync(int bookingId);

        // ===== ADMIN / STAFF OPERATIONS =====

        /// <summary>
        /// Lấy danh sách thanh toán phân trang theo filter
        /// </summary>
        /// <param name="filter">PaymentFilterDto chứa filter, pagination và sorting</param>
        /// <returns>PaginatedResultDto chứa danh sách PaymentDto</returns>
        Task<PaginatedResultDto<PaymentDto>> GetPaymentsAsync(PaymentFilterDto filter);

        /// <summary>
        /// Admin xác nhận thanh toán thủ công
        /// </summary>
        /// <param name="paymentId">ID thanh toán</param>
        /// <param name="dto">Thông tin xác nhận thủ công</param>
        /// <param name="adminUserId">ID admin thực hiện</param>
        /// <returns>True nếu xác nhận thành công, false nếu thất bại</returns>
        Task<bool> ManualConfirmPaymentAsync(int paymentId, ManualConfirmPaymentDto dto, string adminUserId);

        /// <summary>
        /// Admin refund thanh toán
        /// </summary>
        /// <param name="paymentId">ID thanh toán</param>
        /// <param name="dto">Thông tin refund</param>
        /// <param name="adminUserId">ID admin thực hiện</param>
        /// <returns>True nếu refund thành công, false nếu thất bại</returns>
        Task<bool> ManualRefundPaymentAsync(int paymentId, ManualRefundDto dto, string adminUserId);

        // ===== STATISTICS & REPORTS =====

        /// <summary>
        /// Lấy thống kê thanh toán trong khoảng thời gian
        /// </summary>
        /// <param name="fromDate">Ngày bắt đầu</param>
        /// <param name="toDate">Ngày kết thúc</param>
        /// <returns>PaymentStatisticsDto chứa tổng quan các thanh toán</returns>
        Task<PaymentStatisticsDto> GetPaymentStatisticsAsync(DateTime fromDate, DateTime toDate);

        /// <summary>
        /// Lấy báo cáo doanh thu, nhóm theo ngày hoặc tháng
        /// </summary>
        /// <param name="fromDate">Ngày bắt đầu</param>
        /// <param name="toDate">Ngày kết thúc</param>
        /// <param name="groupBy">Nhóm theo "day" hoặc "month"</param>
        /// <returns>RevenueReportDto chứa dữ liệu doanh thu</returns>
        Task<RevenueReportDto> GetRevenueReportAsync(DateTime fromDate, DateTime toDate, string groupBy = "day");
    }
}
