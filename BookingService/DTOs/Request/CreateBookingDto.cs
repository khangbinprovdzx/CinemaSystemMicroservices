using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BookingService.DTOs.Request
{
    /// <summary>
    /// DTO tạo booking mới (reserve seats)
    /// </summary>
    public class CreateBookingDto
    {
        [Required(ErrorMessage = "ShowtimeId là bắt buộc")]
        public int ShowtimeId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ít nhất 1 ghế")]
        [MinLength(1, ErrorMessage = "Phải chọn ít nhất 1 ghế")]
        [MaxLength(5, ErrorMessage = "Tối đa 5 ghế/lần đặt")]
        public List<int> ShowtimeSeatIds { get; set; } = new();

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [MaxLength(100)]
        public string UserEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Họ tên là bắt buộc")]
        [MaxLength(100)]
        public string UserFullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại là bắt buộc")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [MaxLength(20)]
        public string UserPhoneNumber { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Notes { get; set; }
    }
}