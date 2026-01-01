using System;

namespace BookingService.DTOs.Request
{
    /// <summary>
    /// DTO filter booking (cho pagination)
    /// </summary>
    public class BookingFilterDto
    {
        // Filters
        public string? UserId { get; set; } // Filter theo user (Staff/Admin)
        public int? ShowtimeId { get; set; }
        public int? CinemaId { get; set; }
        public string? Status { get; set; } // Pending/Confirmed/Cancelled/Expired
        public string? PaymentStatus { get; set; } // Pending/Paid/Refunded
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        // Pagination
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        // Sorting
        public string? SortBy { get; set; } = "BookingDate"; // BookingDate, TotalPrice
        public string? SortOrder { get; set; } = "desc"; // asc, desc
    }
}