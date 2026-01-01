using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.Seat;
using ShowtimeService.DTOs.Showtime;
using ShowtimeService.Repositories;
using ShowtimeService.Repositories.Interface;
using ShowtimeService.Services.Interface;
using System.Security.Claims;

namespace ShowtimeService.Controllers
{
    /// <summary>
    /// PUBLIC APIs - Customer endpoints
    /// </summary>
    [ApiController]
    [Route("api/showtimes")]
    public class ShowtimesController : ControllerBase
    {
         private readonly IShowtimeService _showtimeService;
        private readonly IShowtimeSeatService _showtimeSeatService; 
        private readonly IUnitOfWork _unitOfWork; 
        private readonly ILogger<ShowtimesController> _logger;

         public ShowtimesController(
            IShowtimeService showtimeService,
            IShowtimeSeatService showtimeSeatService, 
            IUnitOfWork unitOfWork, 
            ILogger<ShowtimesController> logger)
        {
            _showtimeService = showtimeService;
            _showtimeSeatService = showtimeSeatService; 
            _unitOfWork = unitOfWork; 
            _logger = logger;
        }

        // ===== API #1: GET SHOWTIMES LIST WITH FILTER =====
        /// <summary>
        /// [PUBLIC] Lấy danh sách suất chiếu với filter và pagination
        /// </summary>
        /// <remarks>
        /// Filters available:
        /// - movieId: Lọc theo phim
        /// - cinemaId: Lọc theo rạp
        /// - roomId: Lọc theo phòng
        /// - date: Lọc theo ngày cụ thể (yyyy-MM-dd)
        /// - fromDate/toDate: Lọc theo khoảng thời gian
        /// - status: Lọc theo trạng thái (Active, Cancelled, Finished)
        /// - hasAvailableSeats: Chỉ lấy suất còn ghế
        /// 
        /// Pagination:
        /// - pageNumber: Trang số (default: 1)
        /// - pageSize: Số item/trang (default: 20, max: 100)
        /// </remarks>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponseDto<PaginatedResultDto<ShowtimeDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 400)]
        public async Task<ActionResult<ApiResponseDto<PaginatedResultDto<ShowtimeDto>>>> GetShowtimes(
            [FromQuery] ShowtimeFilterDto filter)
        {
            try
            {
                _logger.LogInformation(
                    "📋 Getting showtimes list: Movie={MovieId}, Cinema={CinemaId}, Date={Date}, Page={Page}/{PageSize}",
                    filter.MovieId, filter.CinemaId, filter.Date?.ToString("yyyy-MM-dd"), 
                    filter.PageNumber, filter.PageSize);

                // Validate pagination
                if (filter.PageNumber < 1)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Page number phải >= 1"
                    });
                }

                if (filter.PageSize < 1 || filter.PageSize > 100)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Page size phải từ 1-100"
                    });
                }

                // Validate date range
                if (filter.FromDate.HasValue && filter.ToDate.HasValue 
                    && filter.FromDate.Value > filter.ToDate.Value)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "FromDate phải nhỏ hơn hoặc bằng ToDate"
                    });
                }

                var result = await _showtimeService.GetShowtimesAsync(filter);

                var message = result.TotalCount > 0
                    ? $"Tìm thấy {result.TotalCount} suất chiếu (Trang {result.Page}/{result.TotalPages})"
                    : "Không tìm thấy suất chiếu nào phù hợp";

                return Ok(new ApiResponseDto<PaginatedResultDto<ShowtimeDto>>
                {
                    Success = true,
                    Message = message,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtimes list");
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy danh sách suất chiếu",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #2: GET SHOWTIME DETAIL BY ID =====
        /// <summary>
        /// [PUBLIC] Lấy chi tiết 1 suất chiếu
        /// </summary>
        /// <param name="id">Showtime ID</param>
        /// <returns>Thông tin đầy đủ về suất chiếu (bao gồm movie & room info)</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeDetailDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<ActionResult<ApiResponseDto<ShowtimeDetailDto>>> GetShowtimeById(int id)
        {
            try
            {
                _logger.LogInformation("🔍 Getting showtime detail: {ShowtimeId}", id);

                if (id <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Showtime ID không hợp lệ"
                    });
                }

                var result = await _showtimeService.GetShowtimeByIdAsync(id);

                if (result == null)
                {
                    return NotFound(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = $"Không tìm thấy suất chiếu với ID {id}"
                    });
                }

                return Ok(new ApiResponseDto<ShowtimeDetailDto>
                {
                    Success = true,
                    Message = "Lấy thông tin suất chiếu thành công",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtime {ShowtimeId}", id);
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy chi tiết suất chiếu",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #3: GET SHOWTIME SEATS MAP =====
        /// <summary>
        /// [PUBLIC] Lấy sơ đồ ghế của suất chiếu
        /// </summary>
        /// <param name="id">Showtime ID</param>
        /// <returns>
        /// Sơ đồ ghế với trạng thái:
        /// - Available: Ghế trống
        /// - Reserved: Đang được giữ
        /// - Sold: Đã bán
        /// - Blocked: Bị khóa
        /// </returns>
        /// <remarks>
        /// Nếu user đã đăng nhập, sẽ có thêm field "IsReservedByMe" = true
        /// cho những ghế user đang giữ
        /// </remarks>
        [HttpGet("{id}/seats")]
        [ProducesResponseType(typeof(ApiResponseDto<ShowtimeSeatsDto>), 200)]
        [ProducesResponseType(typeof(ApiResponseDto<object>), 404)]
        public async Task<ActionResult<ApiResponseDto<ShowtimeSeatsDto>>> GetShowtimeSeats(int id)
        {
            try
            {
                _logger.LogInformation("🪑 Getting seat map for showtime {ShowtimeId}", id);

                if (id <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Showtime ID không hợp lệ"
                    });
                }

                // Lấy userId nếu user đã đăng nhập (optional)
                var userId = User.Identity?.IsAuthenticated == true
                    ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                    : null;

                var result = await _showtimeService.GetShowtimeSeatsAsync(id, userId);

                if (result == null)
                {
                    return NotFound(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = $"Không tìm thấy suất chiếu với ID {id}"
                    });
                }

                var message = $"Sơ đồ ghế: {result.AvailableSeats}/{result.TotalSeats} ghế còn trống";

                return Ok(new ApiResponseDto<ShowtimeSeatsDto>
                {
                    Success = true,
                    Message = message,
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting seats for showtime {ShowtimeId}", id);
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy sơ đồ ghế",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #4: GET SHOWTIMES BY MOVIE =====
        /// <summary>
        /// [PUBLIC] Lấy suất chiếu theo phim (group theo ngày và rạp)
        /// </summary>
        /// <param name="movieId">ID phim</param>
        /// <param name="fromDate">Từ ngày (mặc định: hôm nay)</param>
        /// <param name="toDate">Đến ngày (mặc định: 7 ngày sau)</param>
        [HttpGet("by-movie/{movieId}")]
        [ProducesResponseType(typeof(ApiResponseDto<List<ShowtimeGroupDto>>), 200)]
        public async Task<ActionResult<ApiResponseDto<List<ShowtimeGroupDto>>>> GetShowtimesByMovie(
            int movieId,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            try
            {
                if (movieId <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Movie ID không hợp lệ"
                    });
                }

                var result = await _showtimeService.GetShowtimesByMovieAsync(movieId, fromDate, toDate);

                if (!result.Any())
                {
                    return Ok(new ApiResponseDto<List<ShowtimeGroupDto>>
                    {
                        Success = true,
                        Message = "Không tìm thấy suất chiếu nào cho phim này",
                        Data = result
                    });
                }

                var totalShowtimes = result.Sum(g => g.Showtimes.Count);
                return Ok(new ApiResponseDto<List<ShowtimeGroupDto>>
                {
                    Success = true,
                    Message = $"Tìm thấy {totalShowtimes} suất chiếu trong {result.Count} ngày",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtimes by movie {MovieId}", movieId);
                return StatusCode(500, new ApiResponseDto<List<ShowtimeGroupDto>>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy suất chiếu",
                    Data = new List<ShowtimeGroupDto>()
                });
            }
        }

        // ===== API #5: GET SHOWTIMES BY CINEMA =====
        /// <summary>
        /// [PUBLIC] Lấy suất chiếu theo rạp (group theo phim)
        /// </summary>
        /// <param name="cinemaId">ID rạp</param>
        /// <param name="date">Ngày chiếu (mặc định: hôm nay)</param>
        [HttpGet("by-cinema/{cinemaId}")]
        [ProducesResponseType(typeof(ApiResponseDto<List<ShowtimeGroupDto>>), 200)]
        public async Task<ActionResult<ApiResponseDto<List<ShowtimeGroupDto>>>> GetShowtimesByCinema(
            int cinemaId,
            [FromQuery] DateTime? date = null)
        {
            try
            {
                if (cinemaId <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Cinema ID không hợp lệ"
                    });
                }

                var result = await _showtimeService.GetShowtimesByCinemaAsync(cinemaId, date);

                if (!result.Any())
                {
                    return Ok(new ApiResponseDto<List<ShowtimeGroupDto>>
                    {
                        Success = true,
                        Message = "Không tìm thấy suất chiếu nào cho rạp này",
                        Data = result
                    });
                }

                var totalShowtimes = result.Sum(g => g.Showtimes.Count);
                return Ok(new ApiResponseDto<List<ShowtimeGroupDto>>
                {
                    Success = true,
                    Message = $"Tìm thấy {totalShowtimes} suất chiếu cho {result.Count} phim",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtimes by cinema {CinemaId}", cinemaId);
                return StatusCode(500, new ApiResponseDto<List<ShowtimeGroupDto>>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi lấy suất chiếu",
                    Data = new List<ShowtimeGroupDto>()
                });
            }
        }

        // ===== API #6: RESERVE SEATS =====
        [HttpPost("{id}/reserve-seats")]
        //[Authorize]
        [ProducesResponseType(typeof(ApiResponseDto<ReservationDto>), 200)]
        public async Task<ActionResult<ApiResponseDto<ReservationDto>>> ReserveSeats(
            int id,
            [FromBody] ReserveSeatsDto dto)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập để giữ ghế"
                    });
                }

                if (id <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Showtime ID không hợp lệ"
                    });
                }

                if (dto.SeatIds == null || !dto.SeatIds.Any())
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Vui lòng chọn ít nhất 1 ghế"
                    });
                }

                var result = await _showtimeService.ReserveSeatsAsync(id, dto, userId);

                if (result == null)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Không thể giữ ghế. Vui lòng kiểm tra lại ghế đã chọn hoặc release ghế đang giữ."
                    });
                }

                var expiryMinutes = (int)Math.Ceiling(result.RemainingSeconds / 60.0);

                return Ok(new ApiResponseDto<ReservationDto>
                {
                    Success = true,
                    Message = $"Đã giữ {result.ReservedSeats.Count} ghế thành công. " +
                             $"Vui lòng thanh toán trong {expiryMinutes} phút.",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error reserving seats for showtime {ShowtimeId}", id);
                return StatusCode(500, new ApiResponseDto<object>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi giữ ghế",
                    Errors = new List<string> { ex.Message }
                });
            }
        }

        // ===== API #7: RELEASE SEATS =====
        [HttpPost("{id}/release-seats")]
        //[Authorize]
        [ProducesResponseType(typeof(ApiResponseDto<bool>), 200)]
        public async Task<ActionResult<ApiResponseDto<bool>>> ReleaseSeats(
            int id,
            [FromBody] ReleaseSeatsDto dto)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập"
                    });
                }

                if (id <= 0)
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Showtime ID không hợp lệ"
                    });
                }

                if (dto.SeatIds == null || !dto.SeatIds.Any())
                {
                    return BadRequest(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Vui lòng chọn ít nhất 1 ghế để hủy"
                    });
                }

                var result = await _showtimeService.ReleaseSeatsAsync(id, dto, userId);

                if (!result)
                {
                    return BadRequest(new ApiResponseDto<bool>
                    {
                        Success = false,
                        Message = "Không thể hủy giữ ghế. Ghế không thuộc về bạn hoặc đã hết hạn.",
                        Data = false
                    });
                }

                return Ok(new ApiResponseDto<bool>
                {
                    Success = true,
                    Message = $"Đã hủy giữ {dto.SeatIds.Count} ghế thành công",
                    Data = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error releasing seats for showtime {ShowtimeId}", id);
                return StatusCode(500, new ApiResponseDto<bool>
                {
                    Success = false,
                    Message = "Lỗi hệ thống khi hủy giữ ghế",
                    Data = false
                });
            }
        }

        // ===== API #X: GET MY RESERVED SEATS =====
        /// <summary>
        /// [CUSTOMER] Lấy ghế đang giữ của user trong showtime này
        /// ✅ FIXED: Dùng _showtimeSeatService thay vì static call
        /// </summary>
        [HttpGet("{id}/my-reservations")]
        //[Authorize]
        [ProducesResponseType(typeof(ApiResponseDto<List<ShowtimeSeatDto>>), 200)]
        public async Task<ActionResult<ApiResponseDto<List<ShowtimeSeatDto>>>> GetMyReservedSeats(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new ApiResponseDto<object>
                    {
                        Success = false,
                        Message = "Vui lòng đăng nhập"
                    });
                }

                _logger.LogInformation(
                    "🔍 Getting reserved seats for User {UserId} in Showtime {ShowtimeId}",
                    userId, id);

                // ✅ FIX: Dùng injected service
                var seats = await _showtimeSeatService.GetSeatsByShowtimeAsync(id, userId);
                
                // Filter: chỉ lấy ghế Reserved của user này
                var userReservedSeats = seats
                    .Where(s => s.Status == "Reserved" && s.IsReservedByMe)
                    .ToList();

                _logger.LogInformation(
                    "✅ Found {Count} reserved seats for User {UserId}",
                    userReservedSeats.Count, userId);

                return Ok(new ApiResponseDto<List<ShowtimeSeatDto>>
                {
                    Success = true,
                    Message = $"Tìm thấy {userReservedSeats.Count} ghế đang giữ",
                    Data = userReservedSeats
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting reserved seats");
                return StatusCode(500, new ApiResponseDto<List<ShowtimeSeatDto>>
                {
                    Success = false,
                    Message = "Lỗi hệ thống",
                    Data = new List<ShowtimeSeatDto>()
                });
            }
        }

    }
}