using System.ComponentModel.DataAnnotations;

namespace ShowtimeService.DTOs.Showtime
{
    /// <summary>
    /// DTO để cập nhật giá linh hoạt cho suất chiếu
    /// </summary>
    public class UpdateShowtimePricingDto
    {
        /// <summary>
        /// Giá cơ bản mới (áp dụng cho ghế Standard)
        /// </summary>
        [Required(ErrorMessage = "BasePrice là bắt buộc")]
        [Range(0.01, 1000000, ErrorMessage = "BasePrice phải từ 0.01 đến 1,000,000")]
        public decimal BasePrice { get; set; }

        /// <summary>
        /// Phần trăm tăng giá cho ghế VIP (ví dụ: 50 = tăng 50%)
        /// </summary>
        [Range(0, 500, ErrorMessage = "VipPricePercent phải từ 0 đến 500")]
        public decimal? VipPricePercent { get; set; }

        /// <summary>
        /// Phần trăm tăng giá cho ghế Couple (ví dụ: 80 = tăng 80%)
        /// </summary>
        [Range(0, 500, ErrorMessage = "CouplePricePercent phải từ 0 đến 500")]
        public decimal? CouplePricePercent { get; set; }

        /// <summary>
        /// Lý do thay đổi giá (ví dụ: "Giờ vàng", "Ngày lễ", "Khuyến mãi")
        /// </summary>
        [MaxLength(200, ErrorMessage = "PriceUpdateReason không được vượt quá 200 ký tự")]
        public string? PriceUpdateReason { get; set; }

        /// <summary>
        /// Có cập nhật giá cho ghế đã được reserve/sold không?
        /// - false: Chỉ cập nhật ghế Available (mặc định)
        /// - true: Cập nhật tất cả ghế (rủi ro cao)
        /// </summary>
        public bool ApplyToExistingReservations { get; set; } = false;
    }
}