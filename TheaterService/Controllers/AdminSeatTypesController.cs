using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.SeatType;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    /// <summary>
    /// 🔴 ADMIN API - Quản lý loại ghế (chỉ Admin)
    /// </summary>
    [ApiController]
    [Route("api/admin/seat-types")]
    //[Authorize]
    public class AdminSeatTypesController : ControllerBase
    {
        private readonly ISeatTypeService _seatTypeService;
        private readonly ILogger<AdminSeatTypesController> _logger;

        public AdminSeatTypesController(
            ISeatTypeService seatTypeService,
            ILogger<AdminSeatTypesController> logger)
        {
            _seatTypeService = seatTypeService;
            _logger = logger;
        }

        /// <summary>
        /// [ADMIN] #17 - POST /api/admin/seat-types
        /// Tạo loại ghế mới (Normal, VIP, Couple...)
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponseDto<SeatTypeDto>), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> CreateSeatType([FromBody] CreateSeatTypeDto dto)
        {
            try
            {
                // Kiểm tra role Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                
                _logger.LogInformation("🔍 Checking role - Found: {Role}", role ?? "NULL");
                
                if (role != "Admin")
                {
                    _logger.LogWarning("⚠️ User without Admin role tried to create seat type. Current role: {Role}", role ?? "NULL");
                    return Forbid();
                }

                _logger.LogInformation("➕ Admin creating seat type: {TypeName}", dto.TypeName);

                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<SeatTypeDto>.FailResponse(
                        "Dữ liệu không hợp lệ"
                    ));
                }

                var seatType = await _seatTypeService.CreateSeatTypeAsync(dto);

                if (seatType == null)
                {
                    return BadRequest(ApiResponseDto<SeatTypeDto>.FailResponse(
                        "Không thể tạo loại ghế"
                    ));
                }

                _logger.LogInformation("✅ Seat type created successfully: {SeatTypeId}", seatType.SeatTypeId);

                return CreatedAtAction(
                    nameof(GetSeatTypeById),
                    new { id = seatType.SeatTypeId },
                    ApiResponseDto<SeatTypeDto>.SuccessResponse(
                        seatType,
                        "Tạo loại ghế thành công"
                    )
                );
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "⚠️ Invalid operation when creating seat type");
                return BadRequest(ApiResponseDto<SeatTypeDto>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error creating seat type");
                return StatusCode(500, ApiResponseDto<SeatTypeDto>.FailResponse(
                    "Lỗi khi tạo loại ghế"
                ));
            }
        }

        /// <summary>
        /// [ADMIN] #18 - PUT /api/admin/seat-types/{id}
        /// Cập nhật loại ghế (tên, giá, màu...)
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ApiResponseDto<SeatTypeDto>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> UpdateSeatType(int id, [FromBody] UpdateSeatTypeDto dto)
        {
            try
            {
                // Kiểm tra role Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                
                if (role != "Admin")
                {
                    _logger.LogWarning("⚠️ User without Admin role tried to update seat type. Current role: {Role}", role ?? "NULL");
                    return Forbid();
                }

                _logger.LogInformation("✏️ Admin updating seat type: {SeatTypeId}", id);

                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseDto<SeatTypeDto>.FailResponse(
                        "Dữ liệu không hợp lệ"
                    ));
                }

                var seatType = await _seatTypeService.UpdateSeatTypeAsync(id, dto);

                if (seatType == null)
                {
                    return NotFound(ApiResponseDto<SeatTypeDto>.FailResponse(
                        $"Không tìm thấy loại ghế với ID {id}"
                    ));
                }

                _logger.LogInformation("✅ Seat type updated successfully: {SeatTypeId}", id);

                return Ok(ApiResponseDto<SeatTypeDto>.SuccessResponse(
                    seatType,
                    "Cập nhật loại ghế thành công"
                ));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "⚠️ Seat type not found: {SeatTypeId}", id);
                return NotFound(ApiResponseDto<SeatTypeDto>.FailResponse(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "⚠️ Invalid operation when updating seat type");
                return BadRequest(ApiResponseDto<SeatTypeDto>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating seat type: {SeatTypeId}", id);
                return StatusCode(500, ApiResponseDto<SeatTypeDto>.FailResponse(
                    "Lỗi khi cập nhật loại ghế"
                ));
            }
        }

        /// <summary>
        /// [ADMIN] #19 - DELETE /api/admin/seat-types/{id}
        /// Xóa loại ghế (nếu không còn ghế nào dùng)
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> DeleteSeatType(int id)
        {
            try
            {
                // Kiểm tra role Admin
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                
                if (role != "Admin")
                {
                    _logger.LogWarning("⚠️ User without Admin role tried to delete seat type. Current role: {Role}", role ?? "NULL");
                    return Forbid();
                }

                _logger.LogInformation("🗑️ Admin deleting seat type: {SeatTypeId}", id);

                var deleted = await _seatTypeService.DeleteSeatTypeAsync(id);

                if (!deleted)
                {
                    return NotFound(ApiResponseDto<bool>.FailResponse(
                        $"Không tìm thấy loại ghế với ID {id}"
                    ));
                }

                _logger.LogInformation("✅ Seat type deleted successfully: {SeatTypeId}", id);

                return Ok(ApiResponseDto<bool>.SuccessResponse(
                    true,
                    "Xóa loại ghế thành công"
                ));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "⚠️ Seat type not found: {SeatTypeId}", id);
                return NotFound(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "⚠️ Cannot delete seat type {SeatTypeId}", id);
                return BadRequest(ApiResponseDto<bool>.FailResponse(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error deleting seat type: {SeatTypeId}", id);
                return StatusCode(500, ApiResponseDto<bool>.FailResponse(
                    "Lỗi khi xóa loại ghế"
                ));
            }
        }

        /// <summary>
        /// [ADMIN] #20 - GET /api/admin/seat-types
        /// Lấy tất cả loại ghế (cho admin quản lý)
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<List<SeatTypeDto>>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetAllSeatTypesForAdmin()
        {
            try
            {
                // Kiểm tra role Admin hoặc Staff
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                
                if (role != "Admin" && role != "Staff")
                {
                    _logger.LogWarning("⚠️ User without Admin/Staff role tried to access admin seat types. Current role: {Role}", role ?? "NULL");
                    return Forbid();
                }

                _logger.LogInformation("📋 Admin getting all seat types");

                var seatTypes = await _seatTypeService.GetAllSeatTypesAsync();

                return Ok(ApiResponseDto<List<SeatTypeDto>>.SuccessResponse(
                    seatTypes,
                    $"Lấy danh sách {seatTypes.Count} loại ghế thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting all seat types for admin");
                return StatusCode(500, ApiResponseDto<List<SeatTypeDto>>.FailResponse(
                    "Lỗi khi lấy danh sách loại ghế"
                ));
            }
        }

        /// <summary>
        /// [ADMIN] Helper - Lấy chi tiết 1 loại ghế (cho CreatedAtAction)
        /// </summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ApiResponseDto<SeatTypeDto>), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetSeatTypeById(int id)
        {
            try
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    return Forbid();
                }

                var seatType = await _seatTypeService.GetSeatTypeByIdAsync(id);

                if (seatType == null)
                {
                    return NotFound(ApiResponseDto<SeatTypeDto>.FailResponse(
                        $"Không tìm thấy loại ghế với ID {id}"
                    ));
                }

                return Ok(ApiResponseDto<SeatTypeDto>.SuccessResponse(
                    seatType,
                    "Lấy thông tin loại ghế thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting seat type: {SeatTypeId}", id);
                return StatusCode(500, ApiResponseDto<SeatTypeDto>.FailResponse(
                    "Lỗi khi lấy thông tin loại ghế"
                ));
            }
        }

        /// <summary>
        /// [ADMIN] Bonus - Kiểm tra loại ghế có đang được sử dụng không
        /// </summary>
        [HttpGet("{id:int}/usage")]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> CheckSeatTypeUsage(int id)
        {
            try
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    return Forbid();
                }

                var isUsed = await _seatTypeService.IsSeatTypeInUseAsync(id);
                var count = await _seatTypeService.CountSeatsUsingSeatTypeAsync(id);

                var result = new
                {
                    SeatTypeId = id,
                    IsInUse = isUsed,
                    SeatsCount = count
                };

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    result,
                    $"Loại ghế này đang được sử dụng bởi {count} ghế"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error checking seat type usage: {SeatTypeId}", id);
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi khi kiểm tra sử dụng loại ghế"
                ));
            }
        }
    }
}