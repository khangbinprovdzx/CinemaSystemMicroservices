using System.ComponentModel.DataAnnotations;

namespace TheaterService.DTOs.Cinema
{
    /// <summary>
    /// DTO để tạo Cinema mới (Admin)
    /// </summary>
    public class CreateCinemaDto
    {
        [Required(ErrorMessage = "Tên rạp không được để trống")]
        [MaxLength(100, ErrorMessage = "Tên rạp không quá 100 ký tự")]
        public string CinemaName { get; set; } = string.Empty;

        [MaxLength(255, ErrorMessage = "Địa chỉ không quá 255 ký tự")]
        public string? Address { get; set; }

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [MaxLength(20, ErrorMessage = "Số điện thoại không quá 20 ký tự")]
        public string? PhoneNumber { get; set; }

        public string? Description { get; set; }

        [Url(ErrorMessage = "URL ảnh không hợp lệ")]
        public string? ImageUrl { get; set; }
    }
}