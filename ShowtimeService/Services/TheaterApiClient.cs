using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using ShowtimeService.DTOs.Common;
using ShowtimeService.DTOs.External;
using ShowtimeService.Exceptions;
using ShowtimeService.Services.Interface;

namespace ShowtimeService.Services
{
    /// <summary>
    /// HTTP Client gọi TheaterService Internal APIs
    /// IMPROVED: Better error handling, cleaner code
    /// </summary>
    public class TheaterApiClient : ITheaterApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TheaterApiClient> _logger;

        public TheaterApiClient(
            HttpClient httpClient,
            ILogger<TheaterApiClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// Lấy thông tin phòng từ TheaterService
        /// </summary>
        public async Task<RoomInfoDto?> GetRoomInfoAsync(int roomId)
        {
            try
            {
                _logger.LogInformation("🎭 Calling TheaterService GET /api/internal/rooms/{RoomId}", roomId);

                var response = await _httpClient.GetAsync($"/api/internal/rooms/{roomId}");

                // Xử lý HTTP status codes
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Room not found: {RoomId}", roomId);
                    return null;
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError("❌ Unauthorized - API Key invalid for TheaterService");
                    throw new ExternalServiceException("TheaterService", 401, "API Key không hợp lệ");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    
                    _logger.LogError(
                        "TheaterService returned {StatusCode} for room {RoomId}. Error: {Error}",
                        statusCode, roomId, errorContent);

                    throw new ExternalServiceException(
                        "TheaterService",
                        statusCode,
                        $"TheaterService trả về lỗi {statusCode}");
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<RoomDto>>();

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    _logger.LogWarning("TheaterService returned empty/unsuccessful response for room {RoomId}", roomId);
                    return null;
                }

                _logger.LogInformation(
                    " Successfully retrieved room: {RoomId} - {RoomName} ({TotalSeats} seats)",
                    roomId, apiResponse.Data.RoomName, apiResponse.Data.TotalSeats);

                return MapToRoomInfoDto(apiResponse.Data);
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError("⏱️ Timeout calling TheaterService for room {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Request timeout khi gọi TheaterService", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "🔌 Network error calling TheaterService for room {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Lỗi kết nối tới TheaterService", ex);
            }
            catch (ExternalServiceException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error calling TheaterService for room {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Lỗi không xác định khi gọi TheaterService", ex);
            }
        }

        /// <summary>
        /// Lấy layout ghế từ TheaterService
        /// </summary>
        public async Task<SeatLayoutDto?> GetRoomLayoutAsync(int roomId)
        {
            try
            {
                _logger.LogInformation("🪑 Calling TheaterService GET /api/internal/rooms/{RoomId}/layout", roomId);

                var response = await _httpClient.GetAsync($"/api/internal/rooms/{roomId}/layout");

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Room layout not found: {RoomId}", roomId);
                    return null;
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError("❌ Unauthorized - API Key invalid for TheaterService");
                    throw new ExternalServiceException("TheaterService", 401, "API Key không hợp lệ");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    
                    _logger.LogError(
                        "TheaterService returned {StatusCode} for room layout {RoomId}. Error: {Error}",
                        statusCode, roomId, errorContent);

                    throw new ExternalServiceException(
                        "TheaterService",
                        statusCode,
                        $"TheaterService trả về lỗi {statusCode} khi lấy layout");
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<SeatLayoutDto>>();

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    _logger.LogWarning("TheaterService returned empty layout for room {RoomId}", roomId);
                    return null;
                }

                _logger.LogInformation(
                    "✅ Successfully retrieved room layout: {RoomId} - {RoomName} ({TotalSeats} seats, {ActiveSeats} active)",
                    roomId, apiResponse.Data.RoomName, apiResponse.Data.TotalSeats, 
                    apiResponse.Data.Seats.Count(s => s.IsActive));

                return apiResponse.Data;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError("⏱️ Timeout getting room layout {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Request timeout khi lấy room layout", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "🔌 Network error getting room layout {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Lỗi kết nối khi lấy room layout", ex);
            }
            catch (ExternalServiceException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error getting room layout {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Lỗi không xác định khi lấy room layout", ex);
            }
        }

        /// <summary>
        /// Validate phòng có tồn tại và active không
        /// </summary>
        public async Task<bool> ValidateRoomAsync(int roomId)
        {
            try
            {
                _logger.LogInformation("🔍 Validating room with TheaterService: {RoomId}", roomId);

                var response = await _httpClient.GetAsync($"/api/internal/rooms/{roomId}/exists");

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Room not found during validation: {RoomId}", roomId);
                    return false;
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError("❌ Unauthorized - API Key invalid for TheaterService");
                    throw new ExternalServiceException("TheaterService", 401, "API Key không hợp lệ");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    
                    _logger.LogError(
                        "TheaterService validation returned {StatusCode} for room {RoomId}. Error: {Error}",
                        statusCode, roomId, errorContent);

                    throw new ExternalServiceException(
                        "TheaterService",
                        statusCode,
                        $"TheaterService trả về lỗi {statusCode} khi validate");
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<bool>>();

                if (apiResponse == null || !apiResponse.Success)
                {
                    _logger.LogWarning("TheaterService returned invalid validation response for room {RoomId}", roomId);
                    return false;
                }

                var isValid = apiResponse.Data;

                _logger.LogInformation(
                    "✅ Room validation: {RoomId} = {IsValid} (Message: {Message})",
                    roomId, isValid, apiResponse.Message);

                return isValid;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError("⏱️ Timeout validating room {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Request timeout khi validate room", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "🔌 Network error validating room {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Lỗi kết nối khi validate room", ex);
            }
            catch (ExternalServiceException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error validating room {RoomId}", roomId);
                throw new ExternalServiceException("TheaterService", "Lỗi không xác định khi validate room", ex);
            }
        }

        /// <summary>
        /// Validate nhiều phòng cùng lúc
        /// </summary>
        public async Task<Dictionary<int, bool>> ValidateRoomsAsync(List<int> roomIds)
        {
            try
            {
                _logger.LogInformation("🔍 Batch validating {Count} rooms with TheaterService", roomIds.Count);

                var request = new RoomValidationRequestDto { RoomIds = roomIds };
                var response = await _httpClient.PostAsJsonAsync("/api/internal/rooms/validate", request);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError("❌ Unauthorized - API Key invalid for TheaterService");
                    throw new ExternalServiceException("TheaterService", 401, "API Key không hợp lệ");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    
                    _logger.LogError(
                        "TheaterService batch validation returned {StatusCode}. Error: {Error}",
                        statusCode, errorContent);

                    throw new ExternalServiceException(
                        "TheaterService",
                        statusCode,
                        $"TheaterService trả về lỗi {statusCode} khi batch validate");
                }

                var apiResponse = await response.Content
                    .ReadFromJsonAsync<ApiResponseDto<List<RoomValidationResponseDto>>>();

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    _logger.LogWarning("TheaterService returned invalid batch validation response");
                    return new Dictionary<int, bool>();
                }

                var result = apiResponse.Data.ToDictionary(
                    r => r.RoomId,
                    r => r.Exists && r.IsActive);

                _logger.LogInformation(
                    "✅ Successfully validated {Count} rooms ({Valid} valid, {Invalid} invalid)",
                    result.Count, result.Count(kvp => kvp.Value), result.Count(kvp => !kvp.Value));

                return result;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError("⏱️ Timeout batch validating rooms");
                throw new ExternalServiceException("TheaterService", "Request timeout khi batch validate rooms", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "🔌 Network error batch validating rooms");
                throw new ExternalServiceException("TheaterService", "Lỗi kết nối khi batch validate rooms", ex);
            }
            catch (ExternalServiceException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error batch validating rooms");
                throw new ExternalServiceException("TheaterService", "Lỗi không xác định khi batch validate rooms", ex);
            }
        }

        // ===== PRIVATE HELPER =====

        /// <summary>
        /// Map RoomDto từ TheaterService sang RoomInfoDto của ShowtimeService
        /// </summary>
        private RoomInfoDto MapToRoomInfoDto(RoomDto roomDto)
        {
            return new RoomInfoDto
            {
                RoomId = roomDto.RoomId,
                CinemaId = roomDto.CinemaId,
                CinemaName = roomDto.CinemaName,
                RoomName = roomDto.RoomName,
                RoomType = roomDto.RoomType,
                TotalSeats = roomDto.TotalSeats,
                RowCount = roomDto.RowCount,         // ✅ Map từ RoomDto đã fix
                SeatsPerRow = roomDto.SeatsPerRow,   // ✅ Map từ RoomDto đã fix
                IsActive = roomDto.IsActive
            };
        }
    }

    /// <summary>
    /// DTOs cho TheaterService validation
    /// </summary>
    public class RoomValidationRequestDto
    {
        public List<int> RoomIds { get; set; } = new();
    }

    public class RoomValidationResponseDto
    {
        public int RoomId { get; set; }
        public bool Exists { get; set; }
        public bool IsActive { get; set; }
        public int TotalSeats { get; set; }
    }
}