using System;
using System.Collections.Generic;

namespace BookingService.Events.Messages
{
    /// <summary>
    /// 📥 Event nhận từ ShowtimeService → BookingService
    /// Khi user release seats (hủy giữ ghế)
    /// → BookingService sẽ tự động cancel booking tương ứng
    /// </summary>
    public class SeatsReleasedEvent
    {
        // ===== SHOWTIME INFO =====
        public int ShowtimeId { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }

        // ===== USER INFO =====
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;

        // ===== SEATS INFO =====
        public List<int> SeatIds { get; set; } = new();
        public List<string> SeatLabels { get; set; } = new(); // e.g. ["A1", "A2"]
        public int ReleasedSeatsCount { get; set; }

        // ===== METADATA =====
        public DateTime ReleasedAt { get; set; } = DateTime.UtcNow;
        public string Reason { get; set; } = "User released seats"; // "User released seats", "Expired", etc.
        public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
        public string? Notes { get; set; }
    }
}