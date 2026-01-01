using System;

namespace PaymentService.DTOs.Response
{
    /// <summary>
    /// DTO thống kê tổng quan thanh toán
    /// </summary>
    public class PaymentStatisticsDto
    {
        // ====== SUMMARY ======
        public int TotalPayments { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AveragePaymentAmount { get; set; }

        // ====== BY STATUS ======
        public int SuccessCount { get; set; }
        public int PendingCount { get; set; }
        public int ProcessingCount { get; set; }
        public int FailedCount { get; set; }

        public decimal SuccessRevenue { get; set; }
        public decimal SuccessRate { get; set; } // %

        // ====== BY PAYMENT METHOD ======
        public PaymentMethodStats CashStats { get; set; } = new();
        public PaymentMethodStats VNPayStats { get; set; } = new();
        public PaymentMethodStats MomoStats { get; set; } = new();
        public PaymentMethodStats ZaloPayStats { get; set; } = new();

        // ====== TIME RANGE ======
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// DTO thống kê theo từng phương thức thanh toán
    /// </summary>
    public class PaymentMethodStats
    {
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal Percentage { get; set; } // % tổng doanh thu
    }
}
