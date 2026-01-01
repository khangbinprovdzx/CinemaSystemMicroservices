using System.Threading.Tasks;
using BookingService.DTOs.Internal;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// Email service - Gửi email thông báo (Future)
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Gửi email xác nhận booking
        /// </summary>
        Task SendBookingConfirmationAsync(EmailNotificationDto dto);

        /// <summary>
        /// Gửi email hủy booking
        /// </summary>
        Task SendCancellationEmailAsync(EmailNotificationDto dto);

        /// <summary>
        /// Gửi email nhắc nhở (trước 2h showtime)
        /// </summary>
        Task SendReminderEmailAsync(EmailNotificationDto dto);
    }
}