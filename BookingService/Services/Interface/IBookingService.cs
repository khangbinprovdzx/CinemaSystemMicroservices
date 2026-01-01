using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BookingService.DTOs.Request;
using BookingService.DTOs.Response;
using BookingService.DTOs.Common;
using BookingService.DTOs.Internal;
namespace BookingService.Services.Interface
{
    /// <summary>
    /// Core booking service - Quản lý booking lifecycle
    /// ✅ UPDATED: Added InitiatePaymentAsync for RabbitMQ flow
    /// </summary>
    public interface IBookingService
    {
        // ===== PUBLIC APIs (Customer) =====
        /// <summary>
        /// API #1: Tạo booking mới (reserve seats)
        /// </summary>
        Task<BookingDetailResponseDto?> CreateBookingAsync(
            CreateBookingDto dto,
            string userId,
            string jwtToken);

        /// <summary>
        /// API #2: Lấy chi tiết booking
        /// </summary>
        Task<BookingDetailResponseDto?> GetBookingByIdAsync(int bookingId, string userId);

        /// <summary>
        /// API #3: Lấy danh sách bookings của user (history)
        /// </summary>
        Task<PaginatedResultDto<BookingSummaryDto>> GetMyBookingsAsync(
            string userId,
            BookingFilterDto filter);

        /// <summary>
        /// API #4: Khởi tạo thanh toán (RabbitMQ flow)
        /// ✅ NEW: Gửi PaymentRequestedEvent tới PaymentService
        /// </summary>
        Task<BookingDetailResponseDto?> InitiatePaymentAsync(
            int bookingId,
            ConfirmPaymentDto dto,
            string userId);

        /// <summary>
        /// [DEPRECATED] API #4: Xác nhận thanh toán (old flow)
        /// </summary>
        [Obsolete("Use InitiatePaymentAsync() instead")]
        Task<BookingDetailResponseDto?> ConfirmPaymentAsync(
            int bookingId,
            ConfirmPaymentDto dto,
            string userId);

        /// <summary>
        /// API #5: Hủy booking
        /// </summary>
        Task<bool> CancelBookingAsync(
            int bookingId,
            CancelBookingDto dto,
            string userId,
            string jwtToken);

        // ===== STAFF APIs =====

        /// <summary>
        /// API #8: Lấy tất cả bookings (với filter)
        /// </summary>
        Task<PaginatedResultDto<BookingDto>> GetAllBookingsAsync(BookingFilterDto filter);

        /// <summary>
        /// API #11: Hủy booking (Staff/Admin - không giới hạn thời gian)
        /// </summary>
        Task<bool> StaffCancelBookingAsync(int bookingId, CancelBookingDto dto);

        // ===== ADMIN APIs =====

        /// <summary>
        /// API #13: Cập nhật trạng thái booking (manual)
        /// </summary>
        Task<BookingDto?> UpdateBookingStatusAsync(
            int bookingId,
            UpdateBookingStatusDto dto);

        /// <summary>
        /// API #14: Hoàn tiền booking
        /// </summary>
        Task<bool> RefundBookingAsync(int bookingId, RefundBookingDto dto);

        /// <summary>
        /// API #16: Xóa booking (hard delete)
        /// </summary>
        Task<bool> DeleteBookingAsync(int bookingId);

        // ===== INTERNAL APIs =====

        /// <summary>
        /// API #17: Validate booking cho services khác
        /// </summary>
        Task<BookingValidationDto> ValidateBookingAsync(int bookingId);

        /// <summary>
        /// API #18: Lấy booking theo transaction ID
        /// </summary>
        Task<BookingDto?> GetBookingByTransactionIdAsync(string transactionId);

        /// <summary>
        /// API #19: Expire pending bookings (background job)
        /// </summary>
        Task<ExpireBookingsResultDto> ExpirePendingBookingsAsync();

        /// <summary>
        /// API #20: Lấy thông tin seats của booking
        /// </summary>
        Task<BookingSeatInfoDto?> GetBookingSeatsInfoAsync(int bookingId);
    }
}