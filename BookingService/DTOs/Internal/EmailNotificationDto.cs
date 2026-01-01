using System.Collections.Generic;

namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO gửi email notification (future)
    /// </summary>
    public class EmailNotificationDto
    {
        public string ToEmail { get; set; } = string.Empty;
        public string ToName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string TemplateId { get; set; } = string.Empty; // "booking_confirmation", "cancellation"...
        public Dictionary<string, string> TemplateData { get; set; } = new();
    }
}