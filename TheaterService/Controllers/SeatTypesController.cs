using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TheaterService.DTOs.Common;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    /// <summary>
    /// 💺 PUBLIC API - Quản lý loại ghế (không cần đăng nhập)
    /// </summary>
    [ApiController]
    [Route("api/seat-types")]
    public class SeatTypesController : ControllerBase
    {
        private readonly ISeatTypeService _seatTypeService;
        private readonly ILogger<SeatTypesController> _logger;

        public SeatTypesController(
            ISeatTypeService seatTypeService,
            ILogger<SeatTypesController> logger)
        {
            _seatTypeService = seatTypeService;
            _logger = logger;
        }

        /// <summary>
        /// [PUBLIC] #6 - GET /api/seat-types
        /// Lấy tất cả loại ghế (để hiển thị chú thích màu)
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 200)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetAllSeatTypes()
        {
            try
            {
                _logger.LogInformation("📋 Getting all seat types");

                var seatTypes = await _seatTypeService.GetAllSeatTypesAsync();

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    seatTypes,
                    $"Lấy danh sách {seatTypes.Count} loại ghế thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting all seat types");
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi khi lấy danh sách loại ghế"
                ));
            }
        }

        /// <summary>
        /// [PUBLIC] Lấy chi tiết 1 loại ghế theo ID
        /// </summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetSeatTypeById(int id)
        {
            try
            {
                _logger.LogInformation("📋 Getting seat type with ID: {SeatTypeId}", id);

                var seatType = await _seatTypeService.GetSeatTypeByIdAsync(id);

                if (seatType == null)
                {
                    return NotFound(ApiResponseDto<object>.FailResponse(
                        $"Không tìm thấy loại ghế với ID {id}"
                    ));
                }

                return Ok(ApiResponseDto<object>.SuccessResponse(
                    seatType,
                    "Lấy thông tin loại ghế thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting seat type with ID: {SeatTypeId}", id);
                return StatusCode(500, ApiResponseDto<object>.FailResponse(
                    "Lỗi khi lấy thông tin loại ghế"
                ));
            }
        }
    }
}