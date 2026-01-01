using System;

namespace PaymentService.DTOs.Response
{
    /// <summary>
    /// DTO trả về thông tin hóa đơn thanh toán (Invoice)
    /// </summary>
    public class InvoiceDto
    {
        // ====== BASIC INFO ======
        public int InvoiceId { get; set; }
        public int PaymentId { get; set; }
        public int BookingId { get; set; }

        // ====== USER INFO ======
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserPhoneNumber { get; set; } = string.Empty;

        // ====== MOVIE INFO ======
        public string MovieTitle { get; set; } = string.Empty;
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public DateTime ShowDate { get; set; }
        public int TotalSeats { get; set; }
        public string SeatLabels { get; set; } = string.Empty;

        // ====== PAYMENT INFO ======
        public decimal TotalAmount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? TransactionCode { get; set; }

        // ====== INVOICE INFO ======
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }
        public string? Notes { get; set; }
    }
}
