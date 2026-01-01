using Microsoft.AspNetCore.Mvc;
using TheaterService.DTOs.Cinema;
using TheaterService.DTOs.Common;
using TheaterService.DTOs.Room;
using TheaterService.Services.Interface;

namespace TheaterService.Controllers
{
    [ApiController]
    [Route("api/cinemas")]
    public class CinemasController : ControllerBase
    {
        private readonly ICinemaService _cinemaService;
        private readonly ILogger<CinemasController> _logger;

        public CinemasController(ICinemaService cinemaService, ILogger<CinemasController> logger)
        {
            _cinemaService = cinemaService;
            _logger = logger;
        }

        /// <summary>
        /// [PUBLIC] Lấy danh sách rạp chiếu phim (có phân trang, filter)
        /// </summary>
        /// <param name="pageNumber">Số trang (mặc định: 1)</param>
        /// <param name="pageSize">Số item mỗi trang (mặc định: 10)</param>
        /// <param name="search">Tìm kiếm theo tên hoặc địa chỉ</param>
        /// <param name="isActive">Lọc theo trạng thái (mặc định: true - chỉ lấy cinema active)</param>
        /// <returns>Danh sách cinema có phân trang</returns>
        [HttpGet]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<CinemaDto>>>> GetCinemas(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] bool? isActive = true)
        {
            try
            {
                // Validate pagination
                if (pageNumber < 1)
                    return BadRequest(ApiResponseDto<PaginatedResultDto<CinemaDto>>.FailResponse("Số trang phải >= 1"));

                if (pageSize < 1 || pageSize > 100)
                    return BadRequest(ApiResponseDto<PaginatedResultDto<CinemaDto>>.FailResponse("Số item mỗi trang phải từ 1-100"));

                var result = await _cinemaService.GetCinemasAsync(pageNumber, pageSize, search, isActive);

                return Ok(ApiResponseDto<PaginatedResultDto<CinemaDto>>.SuccessResponse(
                    result, 
                    "Lấy danh sách rạp chiếu phim thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCinemas");
                return StatusCode(500, ApiResponseDto<PaginatedResultDto<CinemaDto>>.FailResponse("Đã xảy ra lỗi khi lấy danh sách rạp"));
            }
        }

        /// <summary>
        /// [PUBLIC] Lấy chi tiết 1 rạp chiếu phim
        /// </summary>
        /// <param name="id">ID của rạp</param>
        /// <returns>Thông tin chi tiết rạp</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<CinemaDto>>> GetCinemaById(int id)
        {
            try
            {
                var cinema = await _cinemaService.GetCinemaByIdAsync(id);

                if (cinema == null)
                    return NotFound(ApiResponseDto<CinemaDto>.FailResponse($"Không tìm thấy rạp với ID: {id}"));

                return Ok(ApiResponseDto<CinemaDto>.SuccessResponse(
                    cinema, 
                    "Lấy thông tin rạp thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCinemaById: {CinemaId}", id);
                return StatusCode(500, ApiResponseDto<CinemaDto>.FailResponse("Đã xảy ra lỗi khi lấy thông tin rạp"));
            }
        }

        /// <summary>
        /// [PUBLIC] Lấy danh sách phòng của 1 rạp
        /// </summary>
        /// <param name="id">ID của rạp</param>
        /// <returns>Thông tin rạp kèm danh sách phòng</returns>
        [HttpGet("{id}/rooms")]
        public async Task<ActionResult<ApiResponseDto<List<RoomDto>>>> GetCinemaRooms(int id)
        {
            try
            {
                var cinemaWithRooms = await _cinemaService.GetCinemaWithRoomsAsync(id);

                if (cinemaWithRooms == null)
                    return NotFound(ApiResponseDto<List<RoomDto>>.FailResponse($"Không tìm thấy rạp với ID: {id}"));

                return Ok(ApiResponseDto<List<RoomDto>>.SuccessResponse(
                    cinemaWithRooms.Rooms, 
                    $"Lấy danh sách phòng của rạp '{cinemaWithRooms.CinemaName}' thành công"
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCinemaRooms: {CinemaId}", id);
                return StatusCode(500, ApiResponseDto<List<RoomDto>>.FailResponse("Đã xảy ra lỗi khi lấy danh sách phòng"));
            }
        }
    }
}