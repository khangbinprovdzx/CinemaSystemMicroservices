using System;
using System.Collections.Generic;

namespace PaymentService.DTOs.Response
{
    /// <summary>
    /// DTO báo cáo doanh thu (nhóm theo ngày hoặc tháng)
    /// </summary>
    public class RevenueReportDto
    {
        // ====== SUMMARY ======
        public List<RevenueDataPoint> Data { get; set; } = new();
        public decimal TotalRevenue { get; set; }
        public int TotalPayments { get; set; }

        // ====== GROUPING INFO ======
        public string GroupBy { get; set; } = string.Empty; // "day" hoặc "month"

        // ====== TIME RANGE ======
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }

    /// <summary>
    /// DTO dữ liệu chi tiết doanh thu theo từng mốc thời gian
    /// </summary>
    public class RevenueDataPoint
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty; // Ví dụ: "2025-11-12" hoặc "2025-11"
        public decimal Revenue { get; set; }
        public int PaymentCount { get; set; }
        public decimal AverageAmount { get; set; }
    }
}
