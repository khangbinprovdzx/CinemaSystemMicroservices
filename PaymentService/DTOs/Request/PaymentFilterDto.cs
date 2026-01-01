using System;

namespace PaymentService.DTOs.Request
{
    /// <summary>
    /// DTO dùng để lọc danh sách thanh toán
    /// </summary>
    public class PaymentFilterDto
    {
        // ====== FILTER FIELDS ======
        public string? UserId { get; set; }
        public int? BookingId { get; set; }

        /// <summary>
        /// Trạng thái thanh toán (Pending, Processing, Success, Failed)
        /// </summary>
        public string? PaymentStatus { get; set; }

        /// <summary>
        /// Phương thức thanh toán (Cash, VNPay, Momo, ZaloPay)
        /// </summary>
        public string? PaymentMethod { get; set; }

        /// <summary>
        /// Ngày bắt đầu lọc (UTC)
        /// </summary>
        public DateTime? FromDate { get; set; }

        /// <summary>
        /// Ngày kết thúc lọc (UTC)
        /// </summary>
        public DateTime? ToDate { get; set; }

        // ====== PAGINATION ======
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        // ====== SORTING ======
        /// <summary>
        /// Trường sắp xếp (CreatedAt, Amount)
        /// </summary>
        public string? SortBy { get; set; } = "CreatedAt";

        /// <summary>
        /// Thứ tự sắp xếp (asc, desc)
        /// </summary>
        public string? SortOrder { get; set; } = "desc";
    }
}
