using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TheaterService.DTOs.Cinema;
using TheaterService.DTOs.Common;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    [ApiController]
    [Route("api/admin/cinemas")]
    //[Authorize] // Yêu cầu đăng nhập
    public class AdminCinemasController : ControllerBase
    {
        private readonly ICinemaService _cinemaService;
        private readonly ILogger<AdminCinemasController> _logger;

        public AdminCinemasController(ICinemaService cinemaService, ILogger<AdminCinemasController> logger)
        {
            _cinemaService = cinemaService;
            _logger = logger;
        }

        /// <summary>
        /// [ADMIN] Tạo rạp chiếu phim mới
        /// </summary>
        /// <param name="dto">Thông tin rạp mới</param>
        /// <returns>Rạp vừa tạo</returns>
        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<CinemaDto>>> CreateCinema([FromBody] CreateCinemaDto dto)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to create cinema without admin role", 
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                if (!ModelState.IsValid)
                    return BadRequest(ApiResponseDto<CinemaDto>.FailResponse("Dữ liệu không hợp lệ"));

                var cinema = await _cinemaService.CreateCinemaAsync(dto);

                if (cinema == null)
                    return BadRequest(ApiResponseDto<CinemaDto>.FailResponse("Không thể tạo rạp"));

                _logger.LogInformation("Admin {Email} created cinema: {CinemaName}", 
                    User.FindFirst(ClaimTypes.Email)?.Value, 
                    cinema.CinemaName);

                return CreatedAtAction(
                    nameof(CinemasController.GetCinemaById),
                    "Cinemas",
                    new { id = cinema.CinemaId },
                    ApiResponseDto<CinemaDto>.SuccessResponse(cinema, "Tạo rạp thành công")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating cinema");
                return StatusCode(500, ApiResponseDto<CinemaDto>.FailResponse("Đã xảy ra lỗi khi tạo rạp"));
            }
        }

        /// <summary>
        /// [ADMIN] Cập nhật thông tin rạp
        /// </summary>
        /// <param name="id">ID rạp cần cập nhật</param>
        /// <param name="dto">Thông tin cập nhật</param>
        /// <returns>Rạp sau khi cập nhật</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<ApiResponseDto<CinemaDto>>> UpdateCinema(int id, [FromBody] UpdateCinemaDto dto)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to update cinema without admin role", 
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                if (!ModelState.IsValid)
                    return BadRequest(ApiResponseDto<CinemaDto>.FailResponse("Dữ liệu không hợp lệ"));

                var cinema = await _cinemaService.UpdateCinemaAsync(id, dto);

                if (cinema == null)
                    return NotFound(ApiResponseDto<CinemaDto>.FailResponse($"Không tìm thấy rạp với ID: {id}"));

                _logger.LogInformation("Admin {Email} updated cinema: {CinemaId}", 
                    User.FindFirst(ClaimTypes.Email)?.Value, 
                    id);

                return Ok(ApiResponseDto<CinemaDto>.SuccessResponse(cinema, "Cập nhật rạp thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cinema: {CinemaId}", id);
                return StatusCode(500, ApiResponseDto<CinemaDto>.FailResponse("Đã xảy ra lỗi khi cập nhật rạp"));
            }
        }

        /// <summary>
        /// [ADMIN] Xóa rạp (soft delete - IsActive = false)
        /// </summary>
        /// <param name="id">ID rạp cần xóa</param>
        /// <returns>Kết quả xóa</returns>
        [HttpDelete("{id}")]
        public async Task<ActionResult<ApiResponseDto<bool>>> DeleteCinema(int id)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to delete cinema without admin role", 
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                var result = await _cinemaService.DeleteCinemaAsync(id);

                if (!result)
                    return NotFound(ApiResponseDto<bool>.FailResponse($"Không tìm thấy rạp với ID: {id}"));

                _logger.LogInformation("Admin {Email} deleted cinema: {CinemaId}", 
                    User.FindFirst(ClaimTypes.Email)?.Value, 
                    id);

                return Ok(ApiResponseDto<bool>.SuccessResponse(true, "Xóa rạp thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting cinema: {CinemaId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse("Đã xảy ra lỗi khi xóa rạp"));
            }
        }

        /// <summary>
        /// [ADMIN] Khôi phục rạp đã xóa (IsActive = true)
        /// </summary>
        /// <param name="id">ID rạp cần khôi phục</param>
        /// <returns>Rạp sau khi khôi phục</returns>
        [HttpPost("{id}/restore")]
        public async Task<ActionResult<ApiResponseDto<CinemaDto>>> RestoreCinema(int id)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to restore cinema without admin role", 
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                var cinema = await _cinemaService.RestoreCinemaAsync(id);

                if (cinema == null)
                    return NotFound(ApiResponseDto<CinemaDto>.FailResponse($"Không tìm thấy rạp với ID: {id}"));

                _logger.LogInformation("Admin {Email} restored cinema: {CinemaId}", 
                    User.FindFirst(ClaimTypes.Email)?.Value, 
                    id);

                return Ok(ApiResponseDto<CinemaDto>.SuccessResponse(cinema, "Khôi phục rạp thành công"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring cinema: {CinemaId}", id);
                return StatusCode(500, ApiResponseDto<CinemaDto>.FailResponse("Đã xảy ra lỗi khi khôi phục rạp"));
            }
        }

        /// <summary>
        /// [ADMIN] Lấy tất cả rạp (bao gồm cả đã xóa)
        /// </summary>
        /// <param name="pageNumber">Số trang (mặc định: 1)</param>
        /// <param name="pageSize">Số item mỗi trang (mặc định: 10)</param>
        /// <param name="isActive">Lọc theo trạng thái (null = lấy tất cả)</param>
        /// <returns>Danh sách tất cả rạp có phân trang</returns>
        [HttpGet("all")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<CinemaDto>>>> GetAllCinemas(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] bool? isActive = null)
        {
            try
            {
                // ✅ Kiểm tra quyền Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin")
                {
                    _logger.LogWarning("User {Email} tried to get all cinemas without admin role", 
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    return Forbid();
                }

                // Validate pagination
                if (pageNumber < 1)
                    return BadRequest(ApiResponseDto<PaginatedResultDto<CinemaDto>>.FailResponse("Số trang phải >= 1"));

                if (pageSize < 1 || pageSize > 100)
                    return BadRequest(ApiResponseDto<PaginatedResultDto<CinemaDto>>.FailResponse("Số item mỗi trang phải từ 1-100"));

                var result = await _cinemaService.GetAllCinemasForAdminAsync(pageNumber, pageSize, isActive);

                return Ok(ApiResponseDto<PaginatedResultDto<CinemaDto>>.SuccessResponse(
                    result,
                    "Lấy danh sách tất cả rạp thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all cinemas for admin");
                return StatusCode(500, ApiResponseDto<PaginatedResultDto<CinemaDto>>.FailResponse("Đã xảy ra lỗi khi lấy danh sách rạp"));
            }
        }
    }
}