using System;

namespace BookingService.DTOs.Statistics
{
    /// <summary>
    /// DTO phân tích doanh thu theo thời gian
    /// </summary>
    public class RevenueBreakdownDto
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty; // "2025-01-15" hoặc "Tháng 1/2025"
        public int BookingCount { get; set; }
        public decimal Revenue { get; set; }
        public int TicketsSold { get; set; }
    }
}