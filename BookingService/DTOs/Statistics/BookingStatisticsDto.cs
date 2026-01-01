using System;
using System.Collections.Generic;

namespace BookingService.DTOs.Statistics
{
    /// <summary>
    /// DTO thống kê booking tổng quan
    /// </summary>
    public class BookingStatisticsDto
    {
        // Date Range
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        // Booking Counts
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int ExpiredBookings { get; set; }

        // Revenue
        public decimal TotalRevenue { get; set; }
        public decimal PaidRevenue { get; set; }
        public decimal RefundedAmount { get; set; }

        // Seats
        public int TotalSeatsBooked { get; set; }
        public int TotalTicketsIssued { get; set; }
        public int TotalTicketsUsed { get; set; }

        // Rates
        public decimal BookingConfirmationRate { get; set; } // % confirmed vs total
        public decimal CancellationRate { get; set; } // % cancelled vs total
        public decimal AverageBookingValue { get; set; } // Avg revenue per booking

        // Top Movies
        public List<PopularMovieDto> PopularMovies { get; set; } = new();

        // Peak Hours
        public List<PeakHourDto> PeakHours { get; set; } = new();
    }
}