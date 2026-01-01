using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.Internal;
using ShowtimeService.Helpers;
using ShowtimeService.Services.Interface;
using ShowtimeService.DTOs.Seat;
using ShowtimeService.Repositories.Interface;


namespace ShowtimeService.Controllers
{
    /// <summary>
    /// INTERNAL APIs - Chỉ dành cho các Internal Services (BookingService, PaymentService...)
    /// Xác thực bằng API Key trong header: X-Api-Key
    /// </summary>
    [ApiController]
    [Route("api/internal/showtimes")]
    [ApiKeyAuth] // ✅ Custom attribute kiểm tra API Key
    public class InternalShowtimesController : ControllerBase
    {
        private readonly IShowtimeService _showtimeService;
        private readonly ILogger<InternalShowtimesController> _logger;
        private readonly IUnitOfWork _unitOfWork;

        public InternalShowtimesController(
            IShowtimeService showtimeService,
            ILogger<InternalShowtimesController> logger,
            IUnitOfWork unitOfWork)
        {
            _showtimeService = showtimeService;
            _logger = logger;
            _unitOfWork = unitOfWork;
        }

        // ===== API #17: CONFIRM BOOKING =====

        /// <summary>
        /// [INTERNAL] BookingService xác nhận đặt vé thành công → chuyển ghế sang "Sold"
        /// </summary>
        /// <param name="id">Showtime ID</param>
        /// <param name="dto">Thông tin booking (BookingId, SeatIds, UserId)</param>
        /// <returns>true nếu thành công</returns>
        [HttpPost("{id}/confirm-booking")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<IActionResult> ConfirmBooking(
            [FromRoute] int id,
            [FromBody] ConfirmBookingDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🔒 [INTERNAL] Confirming Booking {BookingId} for Showtime {ShowtimeId} ({Count} seats)",
                    dto.BookingId, id, dto.SeatIds.Count);

                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var result = await _showtimeService.ConfirmBookingAsync(id, dto);

                if (!result)
                {
                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không thể xác nhận booking. Ghế có thể không còn được giữ bởi user này.",
                        Data = false
                    });
                }

                _logger.LogInformation(
                    "✅ [INTERNAL] Successfully confirmed Booking {BookingId}",
                    dto.BookingId);

                return Ok(new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = $"Xác nhận booking thành công ({dto.SeatIds.Count} ghế)",
                    Data = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error confirming Booking {BookingId}", dto.BookingId);
                return StatusCode(500, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi xác nhận booking",
                    Data = false,
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #18: CANCEL BOOKING =====

        /// <summary>
        /// [INTERNAL] BookingService hủy booking → giải phóng ghế (Sold → Available)
        /// </summary>
        /// <param name="id">Showtime ID</param>
        /// <param name="dto">Thông tin booking (BookingId, SeatIds)</param>
        /// <returns>true nếu thành công</returns>
        [HttpPost("{id}/cancel-booking")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<IActionResult> CancelBooking(
            [FromRoute] int id,
            [FromBody] CancelBookingDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🔙 [INTERNAL] Canceling Booking {BookingId} for Showtime {ShowtimeId} ({Count} seats)",
                    dto.BookingId, id, dto.SeatIds.Count);

                if (!ModelState.IsValid)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Dữ liệu không hợp lệ",
                        Errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                            .ToList()
                    });
                }

                var result = await _showtimeService.CancelBookingAsync(id, dto);

                if (!result)
                {
                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không thể hủy booking. Ghế có thể không thuộc booking này hoặc suất chiếu đã bắt đầu.",
                        Data = false
                    });
                }

                _logger.LogInformation(
                    "✅ [INTERNAL] Successfully canceled Booking {BookingId}",
                    dto.BookingId);

                return Ok(new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = $"Hủy booking thành công ({dto.SeatIds.Count} ghế đã được giải phóng)",
                    Data = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error canceling Booking {BookingId}", dto.BookingId);
                return StatusCode(500, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi hủy booking",
                    Data = false,
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #19: VALIDATE SHOWTIME =====

        /// <summary>
        /// [INTERNAL] Validate suất chiếu cho BookingService
        /// Kiểm tra: tồn tại, active, chưa bắt đầu, còn ghế
        /// </summary>
        /// <param name="id">Showtime ID</param>
        /// <returns>ShowtimeValidationDto với thông tin chi tiết</returns>
        [HttpGet("{id}/validate")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeValidationDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<IActionResult> ValidateShowtime([FromRoute] int id)
        {
            try
            {
                _logger.LogInformation("🔍 [INTERNAL] Validating Showtime {ShowtimeId}", id);

                var result = await _showtimeService.ValidateShowtimeAsync(id);

                if (!result.IsValid)
                {
                    _logger.LogWarning(
                        "⚠️ [INTERNAL] Showtime {ShowtimeId} validation failed: {Error}",
                        id, result.ErrorMessage);

                    return Ok(new ApiResponseDto<ShowtimeValidationDto>
                    {
                        Success = false,
                        Message = result.ErrorMessage ?? "Suất chiếu không hợp lệ",
                        Data = result
                    });
                }

                _logger.LogInformation("✅ [INTERNAL] Showtime {ShowtimeId} is valid", id);

                return Ok(new ApiResponseDto<ShowtimeValidationDto>
                {
                    Success = true,
                    Message = "Suất chiếu hợp lệ",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error validating Showtime {ShowtimeId}", id);
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi validate suất chiếu",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #20: CHECK SEAT AVAILABILITY =====

        /// <summary>
        /// [INTERNAL] Kiểm tra ghế có available không (cho BookingService)
        /// Trả về chi tiết trạng thái từng ghế
        /// </summary>
        /// <param name="showtimeId">Showtime ID</param>
        /// <param name="seatIds">Danh sách Seat IDs cần kiểm tra</param>
        /// <returns>SeatAvailabilityDto với thông tin chi tiết</returns>
        /// <remarks>
        /// Query params format: ?showtimeId=1&seatIds=1&seatIds=2&seatIds=3
        /// </remarks>
        [HttpGet("check-availability")]
        [ProducesResponseType(typeof(ApiResponseDto<SeatAvailabilityDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        public async Task<IActionResult> CheckSeatAvailability(
            [FromQuery] int showtimeId,
            [FromQuery] List<int> seatIds)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [INTERNAL] Checking availability for Showtime {ShowtimeId} ({Count} seats)",
                    showtimeId, seatIds.Count);

                // ===== VALIDATION =====
                if (showtimeId <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Showtime ID không hợp lệ"
                    });
                }

                if (seatIds == null || !seatIds.Any())
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Vui lòng cung cấp danh sách ghế cần kiểm tra"
                    });
                }

                if (seatIds.Any(id => id <= 0))
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Seat IDs không hợp lệ"
                    });
                }

                // ===== CHECK AVAILABILITY =====
                var result = await _showtimeService.CheckSeatAvailabilityAsync(showtimeId, seatIds);

                var message = result.AllSeatsAvailable
                    ? $"Tất cả {seatIds.Count} ghế đều available"
                    : $"{result.UnavailableSeatIds.Count}/{seatIds.Count} ghế không available";

                _logger.LogInformation(
                    "✅ [INTERNAL] Seat availability check completed: {Message}",
                    message);

                return Ok(new ApiResponseDto<SeatAvailabilityDto>
                {
                    Success = true,
                    Message = message,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "❌ Error checking seat availability for Showtime {ShowtimeId}",
                    showtimeId);

                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi kiểm tra ghế",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #21: GET USER RESERVED SEATS (INTERNAL) =====
        [HttpGet("{showtimeId}/user/{userId}/reservations")]
        [ProducesResponseType(typeof(ApiResponseDto<List<int>>), 200)]
        public async Task<IActionResult> GetUserReservedSeatsInternal(
            int showtimeId,
            string userId)
        {
            _logger.LogInformation(
                "🔍 [INTERNAL] Getting reserved seats for User {UserId} in Showtime {ShowtimeId}",
                userId, showtimeId);

            var seatIds = await _showtimeService
                .GetReservedSeatIdsByUserAsync(showtimeId, userId);

            return Ok(new ApiResponseDto<List<int>>
            {
                Success = true,
                Message = $"User đang giữ {seatIds.Count} ghế",
                Data = seatIds
            });
        }

        [HttpGet("{id}/seats-by-ids")]
        public async Task<IActionResult> GetSeatsByIds(
            int id,
            [FromQuery] List<int> seatIds)
        {
            var seats = await _showtimeService.GetSeatsByIdsAsync(id, seatIds);

            return Ok(new ApiResponseDto<List<ShowtimeSeatDto>>
            {
                Success = true,
                Data = seats
            });
        }

        /// <summary>
        /// [INTERNAL] Reset reservation timer (BookingService → ShowtimeService)
        /// Auth: X-Api-Key
        /// </summary>
        [HttpPost("{id}/reset-timer")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        public async Task<ActionResult<ApiResponseDto<bool>>> ResetReservationTimer(
            int id,
            [FromBody] ResetTimerDto dto)
        {
            try
            {
                // ===== VALIDATION 0: UserId =====
                if (string.IsNullOrWhiteSpace(dto.UserId))
                {
                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "UserId không hợp lệ",
                        Data = false
                    });
                }

                _logger.LogInformation(
                    "⏱️ [INTERNAL] Resetting timer for {Count} seats to {Minutes} minutes (User: {UserId})",
                    dto.SeatIds.Count, dto.NewMinutes, dto.UserId);

                // ===== VALIDATION 1: Input =====
                if (dto.SeatIds == null || !dto.SeatIds.Any())
                {
                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Danh sách ghế không được rỗng",
                        Data = false
                    });
                }

                if (dto.NewMinutes < 5 || dto.NewMinutes > 15)
                {
                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Timer phải từ 5-15 phút",
                        Data = false
                    });
                }

                // ===== STEP 1: GET SEATS =====
                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(dto.SeatIds);

                if (!seats.Any())
                {
                    _logger.LogWarning(
                        "❌ No seats found with IDs: [{SeatIds}]",
                        string.Join(", ", dto.SeatIds));

                    return NotFound(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không tìm thấy ghế",
                        Data = false
                    });
                }

                // ===== VALIDATION 2: Seat ownership & status =====
                var invalidSeats = seats.Where(s =>
                    s.ShowtimeId != id ||
                    s.Status != "Reserved" ||
                    s.ReservedByUserId != dto.UserId).ToList();

                if (invalidSeats.Any())
                {
                    _logger.LogWarning(
                        "❌ Invalid seats for timer reset: [{SeatIds}]",
                        string.Join(", ", invalidSeats.Select(s => s.ShowtimeSeatId)));

                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Một số ghế không hợp lệ hoặc không thuộc user",
                        Data = false
                    });
                }

                // ===== STEP 2: RESET TIMER =====
                var newReservedUntil = DateTime.UtcNow.AddMinutes(dto.NewMinutes);

                foreach (var seat in seats)
                {
                    seat.ReservedUntil = newReservedUntil;
                    seat.UpdatedAt = DateTime.UtcNow;
                }

                await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seats);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ [INTERNAL] Reset timer success for {Count} seats until {Until}",
                    seats.Count, newReservedUntil.ToString("HH:mm:ss"));

                return Ok(new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = $"Đã gia hạn {seats.Count} ghế thêm {dto.NewMinutes} phút",
                    Data = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error resetting reservation timer");
                return StatusCode(500, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Lỗi hệ thống",
                    Data = false
                });
            }
        }


    }
}