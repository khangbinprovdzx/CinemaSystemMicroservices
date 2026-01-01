using System;
using System.Collections.Generic;

namespace BookingService.DTOs.Statistics
{
    /// <summary>
    /// DTO báo cáo doanh thu
    /// </summary>
    public class RevenueReportDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string GroupBy { get; set; } = "day"; // day, month, cinema

        // Totals
        public decimal TotalRevenue { get; set; }
        public int TotalBookings { get; set; }
        public decimal AverageOrderValue { get; set; }

        // Breakdown
        public List<RevenueBreakdownDto> Breakdown { get; set; } = new();

        // Payment Methods
        public Dictionary<string, decimal> RevenueByPaymentMethod { get; set; } = new();

        // Cinema Performance (nếu group by cinema)
        public List<CinemaRevenueDto> CinemaRevenues { get; set; } = new();
    }
}