using Microsoft.AspNetCore.Mvc;
using BookingService.Services.Interface;
using BookingService.DTOs.Request;
using BookingService.DTOs.Response;
using BookingService.Helpers;

namespace BookingService.Controllers
{
    /// <summary>
    /// 🔴 ADMIN APIs - Quản lý booking (Admin only)
    /// </summary>
    [ApiController]
    [Route("api/admin/bookings")]
    public class AdminBookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly ILogger<AdminBookingController> _logger;

        public AdminBookingController(
            IBookingService bookingService,
            ILogger<AdminBookingController> logger)
        {
            _bookingService = bookingService;
            _logger = logger;
        }

        // ===== API #13: UPDATE BOOKING STATUS =====

        /// <summary>
        /// API #13: Cập nhật trạng thái booking (Admin manual override)
        /// </summary>
        /// <remarks>
        /// **Admin only** - Cho phép chuyển bất kỳ status nào (for troubleshooting)
        /// 
        /// Valid statuses: Pending, Confirmed, Cancelled, Expired
        /// 
        /// **Lưu ý:**
        /// - Pending → Confirmed: Tự động confirm seats và generate tickets
        /// - Any → Cancelled: Tự động release seats, invalidate tickets, refund (nếu đã thanh toán)
        /// - Pending → Expired: Tự động release seats
        /// </remarks>
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateBookingStatus(
            int id,
            [FromBody] UpdateBookingStatusDto dto)
        {
            try
            {
                // ===== AUTHORIZATION CHECK =====
                if (!JwtHelper.IsAuthenticated(HttpContext))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập"
                    });
                }

                if (!JwtHelper.IsAdmin(HttpContext))
                {
                    return Forbid("Chỉ Admin mới có quyền cập nhật trạng thái booking");
                }

                // ===== VALIDATE INPUT =====
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Dữ liệu không hợp lệ",
                        errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                _logger.LogInformation(
                    "🔄 [ADMIN] Request update Booking {BookingId} status to {Status}",
                    id, dto.Status);

                // ===== CALL SERVICE =====
                var result = await _bookingService.UpdateBookingStatusAsync(id, dto);

                if (result == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"Không tìm thấy booking {id} hoặc không thể cập nhật trạng thái"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = $"Đã cập nhật trạng thái booking thành {dto.Status}",
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating booking {BookingId} status", id);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi hệ thống khi cập nhật trạng thái booking",
                    error = ex.Message
                });
            }
        }

        // ===== API #16: DELETE BOOKING =====

        /// <summary>
        /// API #16: Xóa booking (Hard delete - Admin only)
        /// </summary>
        /// <remarks>
        /// **Admin only** - Xóa vĩnh viễn booking và tất cả dữ liệu liên quan
        /// 
        /// **Điều kiện:**
        /// - Chỉ có thể xóa booking có Status = Cancelled hoặc Expired
        /// - Không thể xóa Pending hoặc Confirmed bookings
        /// 
        /// **Lưu ý:**
        /// - Sẽ xóa cascade: BookingDetails, Tickets, PaymentHistories
        /// - Tự động release seats nếu chưa được release
        /// - Thao tác này KHÔNG THỂ HOÀN TÁC!
        /// </remarks>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBooking(int id)
        {
            try
            {
                // ===== AUTHORIZATION CHECK =====
                if (!JwtHelper.IsAuthenticated(HttpContext))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Vui lòng đăng nhập"
                    });
                }

                if (!JwtHelper.IsAdmin(HttpContext))
                {
                    return Forbid("Chỉ Admin mới có quyền xóa booking");
                }

                _logger.LogInformation("🗑️ [ADMIN] Request delete Booking {BookingId}", id);

                // ===== CALL SERVICE =====
                bool deleted = await _bookingService.DeleteBookingAsync(id);

                if (!deleted)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Không thể xóa booking. Chỉ có thể xóa booking có trạng thái Cancelled hoặc Expired."
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = $"Đã xóa booking {id} thành công"
                });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("❌ Booking {BookingId} not found", id);
                return NotFound(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error deleting booking {BookingId}", id);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi hệ thống khi xóa booking",
                    error = ex.Message
                });
            }
        }
    }
}