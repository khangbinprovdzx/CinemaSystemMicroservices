using System.ComponentModel.DataAnnotations;

namespace TheaterService.DTOs.SeatType
{
    /// <summary>
    /// DTO để tạo SeatType mới (Admin)
    /// </summary>
    public class CreateSeatTypeDto
    {
        [Required(ErrorMessage = "Tên loại ghế không được để trống")]
        [MaxLength(50, ErrorMessage = "Tên loại ghế không quá 50 ký tự")]
        public string TypeName { get; set; } = string.Empty;

        [MaxLength(255, ErrorMessage = "Mô tả không quá 255 ký tự")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Giá phụ thu không được để trống")]
        [Range(0, 1000000, ErrorMessage = "Giá phụ thu từ 0-1,000,000")]
        public decimal ExtraPrice { get; set; }

        [RegularExpression(@"^#([A-Fa-f0-9]{6})$", ErrorMessage = "ColorCode phải có định dạng #RRGGBB")]
        [MaxLength(7)]
        public string? ColorCode { get; set; }

        [MaxLength(50)]
        public string? Icon { get; set; }
    }
}