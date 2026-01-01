using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BookingService.DTOs.External;
using BookingService.Services.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookingService.Services
{
    /// <summary>
    /// HTTP Client để gọi ShowtimeService APIs
    /// ✅ Internal APIs: Sử dụng X-Api-Key header
    /// ✅ Public APIs: Sử dụng JWT Bearer token
    /// ✅ Polly policies: Retry, Circuit Breaker, Timeout
    /// </summary>
    public class ShowtimeApiClient : IShowtimeApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ShowtimeApiClient> _logger;
        private readonly string _apiKey;

        public ShowtimeApiClient(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ShowtimeApiClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["ExternalServices:ShowtimeService:ApiKey"]
                ?? throw new InvalidOperationException("ShowtimeService ApiKey not configured");


            // LOG DEBUG
            _logger.LogInformation("🔑 API Key: {ApiKey}", _apiKey);
            _logger.LogInformation("🌐 Base URL: {Url}", _httpClient.BaseAddress);

            // Log headers để debug
            _logger.LogInformation("📋 Headers:");
            foreach (var h in _httpClient.DefaultRequestHeaders)
            {
                _logger.LogInformation("  {Key}: {Value}", h.Key, string.Join(", ", h.Value));
            }
        }

        // ===== HELPER: Tạo HttpClient clone với JWT =====
        
        /// <summary>
        /// Tạo HttpRequestMessage với JWT token cho Public APIs
        /// </summary>
        private HttpRequestMessage CreateRequestWithJwt(
            HttpMethod method,
            string requestUri,
            string jwtToken)
        {
            var request = new HttpRequestMessage(method, requestUri);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", jwtToken);

            // ❌ XOÁ DÒNG NÀY
            // request.Headers.Add("X-Api-Key", _apiKey);

            request.Headers.Add("User-Agent", "BookingService/1.0");

            return request;
        }

        // ===== API #1: VALIDATE SHOWTIME (INTERNAL) =====

        /// <summary>
        /// [INTERNAL] Validate showtime có hợp lệ không
        /// Endpoint: GET /api/internal/showtimes/{id}/validate
        /// Auth: X-Api-Key
        /// </summary>
        public async Task<ShowtimeValidationDto> ValidateShowtimeAsync(int showtimeId)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [INTERNAL] Validating Showtime {ShowtimeId} via ShowtimeService",
                    showtimeId);

                var response = await _httpClient.GetAsync(
                    $"/api/internal/showtimes/{showtimeId}/validate");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "⚠️ ShowtimeService returned {StatusCode} for Showtime {ShowtimeId}",
                        response.StatusCode, showtimeId);

                    return new ShowtimeValidationDto
                    {
                        IsValid = false,
                        ShowtimeId = showtimeId,
                        ErrorMessage = $"Lỗi khi validate showtime (HTTP {response.StatusCode})"
                    };
                }

                // ✅ DEBUG: Log raw JSON response
                var rawJson = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("📄 Raw validation response: {Json}", rawJson);

                // Parse response
                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<ShowtimeValidationDto>>();

                if (apiResponse?.Data == null)
                {
                    _logger.LogWarning("⚠️ ShowtimeService returned null data for Showtime {ShowtimeId}", showtimeId);
                    return new ShowtimeValidationDto
                    {
                        IsValid = false,
                        ShowtimeId = showtimeId,
                        ErrorMessage = "Không nhận được dữ liệu từ ShowtimeService"
                    };
                }

                var data = apiResponse.Data;

                // ✅ CRITICAL LOG: Check if validation data is complete
                _logger.LogInformation(
                    "🔍 [DEBUG] Validation response: " +
                    "IsValid={IsValid}, " +
                    "MovieTitle='{MovieTitle}', " +
                    "CinemaName='{CinemaName}', " +
                    "RoomName='{RoomName}', " +
                    "BasePrice={BasePrice}, " +
                    "StartTime={StartTime}",
                    data.IsValid,
                    data.MovieTitle ?? "(NULL)",
                    data.CinemaName ?? "(NULL)",
                    data.RoomName ?? "(NULL)",
                    data.BasePrice ?? 0,
                    data.StartTime);

                // ✅ FIX: If critical fields are missing, fetch from GetShowtimeInfo
                if (string.IsNullOrWhiteSpace(data.MovieTitle) || 
                    string.IsNullOrWhiteSpace(data.CinemaName))
                {
                    _logger.LogWarning(
                        "⚠️ Validation missing MovieTitle/CinemaName. " +
                        "Fetching from GetShowtimeInfo API...");

                    var showtimeInfo = await GetShowtimeInfoAsync(showtimeId);

                    if (showtimeInfo != null)
                    {
                        // ✅ FILL MISSING DATA from GetShowtimeInfo
                        data.MovieTitle = showtimeInfo.MovieTitle;
                        data.CinemaName = showtimeInfo.CinemaName;
                        data.RoomName = showtimeInfo.RoomName;
                        data.BasePrice = showtimeInfo.BasePrice;
                        data.StartTime = showtimeInfo.StartTime;
                        data.MovieId = showtimeInfo.MovieId;
                        data.CinemaId = showtimeInfo.CinemaId;
                        data.RoomId = showtimeInfo.RoomId;

                        _logger.LogInformation(
                            "✅ Filled missing data from GetShowtimeInfo: " +
                            "Movie='{MovieTitle}', Cinema='{CinemaName}', Room='{RoomName}'",
                            data.MovieTitle, data.CinemaName, data.RoomName);
                    }
                    else
                    {
                        _logger.LogError(
                            "❌ Failed to fetch showtime info for ShowtimeId={ShowtimeId}. " +
                            "Cannot proceed with booking.",
                            showtimeId);

                        return new ShowtimeValidationDto
                        {
                            IsValid = false,
                            ShowtimeId = showtimeId,
                            ErrorMessage = "Không thể lấy thông tin chi tiết suất chiếu"
                        };
                    }
                }

                _logger.LogInformation(
                    "✅ Showtime {ShowtimeId} validation completed: {IsValid} - {Message}",
                    showtimeId, data.IsValid, data.ErrorMessage ?? "Valid");

                return data;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "❌ HTTP error validating Showtime {ShowtimeId}", showtimeId);
                return new ShowtimeValidationDto
                {
                    IsValid = false,
                    ShowtimeId = showtimeId,
                    ErrorMessage = "Không thể kết nối tới ShowtimeService"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error validating Showtime {ShowtimeId}", showtimeId);
                return new ShowtimeValidationDto
                {
                    IsValid = false,
                    ShowtimeId = showtimeId,
                    ErrorMessage = "Lỗi hệ thống khi validate showtime"
                };
            }
        }


        // ===== API #2: CHECK SEAT AVAILABILITY (INTERNAL) =====

        /// <summary>
        /// [INTERNAL] Kiểm tra ghế available
        /// Endpoint: GET /api/internal/showtimes/check-availability
        /// Auth: X-Api-Key
        /// </summary>
        public async Task<SeatAvailabilityDto> CheckSeatAvailabilityAsync(
            int showtimeId,
            List<int> seatIds)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [INTERNAL] Checking availability for Showtime {ShowtimeId} ({Count} seats)",
                    showtimeId, seatIds.Count);

                // Build query string
                var queryParams = $"showtimeId={showtimeId}";
                foreach (var seatId in seatIds)
                {
                    queryParams += $"&seatIds={seatId}";
                }

                var response = await _httpClient.GetAsync(
                    $"/api/internal/showtimes/check-availability?{queryParams}");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "⚠️ ShowtimeService returned {StatusCode} when checking seats",
                        response.StatusCode);

                    return new SeatAvailabilityDto
                    {
                        ShowtimeId = showtimeId,
                        AllSeatsAvailable = false,
                        AvailableSeatIds = new List<int>(),
                        UnavailableSeatIds = seatIds,
                        SeatStatuses = seatIds.ToDictionary(id => id, _ => "CheckFailed")
                    };
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<SeatAvailabilityDto>>();

                if (apiResponse?.Data == null)
                {
                    _logger.LogWarning("⚠️ ShowtimeService returned null data");
                    return new SeatAvailabilityDto
                    {
                        ShowtimeId = showtimeId,
                        AllSeatsAvailable = false,
                        UnavailableSeatIds = seatIds
                    };
                }

                _logger.LogInformation(
                    "✅ Seat availability: {Available}/{Total} seats available",
                    apiResponse.Data.AvailableSeatIds.Count, seatIds.Count);

                return apiResponse.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error checking seat availability");
                return new SeatAvailabilityDto
                {
                    ShowtimeId = showtimeId,
                    AllSeatsAvailable = false,
                    UnavailableSeatIds = seatIds
                };
            }
        }

        public async Task<List<ShowtimeSeatDto>> GetSeatDetailsAsync(
            int showtimeId,
            List<int> seatIds)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [INTERNAL] Getting seat details for Showtime {ShowtimeId}: [{Seats}]",
                    showtimeId,
                    string.Join(", ", seatIds));

                // Build query: ?seatIds=1&seatIds=2
                var query = string.Join("&", seatIds.Select(id => $"seatIds={id}"));

                var response = await _httpClient.GetAsync(
                    $"/api/internal/showtimes/{showtimeId}/seats-by-ids?{query}");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "⚠️ Failed to get seat details: {StatusCode}",
                        response.StatusCode);

                    return new List<ShowtimeSeatDto>();
                }

                var apiResponse =
                    await response.Content.ReadFromJsonAsync<ApiResponse<List<ShowtimeSeatDto>>>();

                return apiResponse?.Data ?? new List<ShowtimeSeatDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting seat details");
                return new List<ShowtimeSeatDto>();
            }
        }

        // ===== API #3: RESERVE SEATS (PUBLIC - Cần JWT) =====

        /// <summary>
        /// [PUBLIC] Reserve seats (giữ ghế 10 phút)
        /// Endpoint: POST /api/showtimes/{id}/reserve-seats
        /// Auth: Bearer JWT Token
        /// </summary>
        public async Task<ReservationResponseDto?> ReserveSeatsAsync(
            int showtimeId,
            ReserveSeatsRequestDto dto,
            string userId,
            string jwtToken)
        {
            try
            {
                _logger.LogInformation(
                    "🔒 [PUBLIC] Reserving {Count} seats for User {UserId} in Showtime {ShowtimeId}",
                    dto.SeatIds.Count, userId, showtimeId);

                var requestBody = new
                {
                    seatIds = dto.SeatIds,
                    reservationMinutes = dto.ReservationMinutes
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");

                // Tạo request với JWT token
                var request = CreateRequestWithJwt(
                    HttpMethod.Post,
                    $"/api/showtimes/{showtimeId}/reserve-seats",
                    jwtToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning(
                        "⚠️ Failed to reserve seats: {StatusCode} - {Error}",
                        response.StatusCode, errorContent);

                    return null;
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<ReservationResponseDto>>();

                if (apiResponse?.Data == null)
                {
                    _logger.LogWarning("⚠️ ShowtimeService returned null reservation data");
                    return null;
                }

                _logger.LogInformation(
                    "✅ Successfully reserved {Count} seats (Total: {Total}đ, Valid until: {Until})",
                    dto.SeatIds.Count,
                    apiResponse.Data.TotalPrice,
                    apiResponse.Data.ReservedUntil.ToString("HH:mm:ss"));

                return apiResponse.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error reserving seats");
                return null;
            }
        }

        // ===== API #4: RELEASE SEATS (PUBLIC - Cần JWT) =====

        /// <summary>
        /// [PUBLIC] Release seats (hủy giữ ghế)
        /// Endpoint: POST /api/showtimes/{id}/release-seats
        /// Auth: Bearer JWT Token
        /// </summary>
        public async Task<bool> ReleaseSeatsAsync(
            int showtimeId,
            ReleaseSeatsRequestDto dto,
            string userId,
            string jwtToken)
        {
            try
            {
                _logger.LogInformation(
                    "🔓 [PUBLIC] Releasing {Count} seats for User {UserId} in Showtime {ShowtimeId}",
                    dto.SeatIds.Count, userId, showtimeId);

                var content = new StringContent(
                    JsonSerializer.Serialize(dto),
                    Encoding.UTF8,
                    "application/json");

                // Tạo request với JWT token
                var request = CreateRequestWithJwt(
                    HttpMethod.Post,
                    $"/api/showtimes/{showtimeId}/release-seats",
                    jwtToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning(
                        "⚠️ Failed to release seats: {StatusCode} - {Error}",
                        response.StatusCode, errorContent);

                    return false;
                }

                _logger.LogInformation(
                    "✅ Successfully released {Count} seats in Showtime {ShowtimeId}",
                    dto.SeatIds.Count, showtimeId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error releasing seats");
                return false;
            }
        }

        // ===== API #5: CONFIRM BOOKING (INTERNAL) =====

        /// <summary>
        /// [INTERNAL] Confirm booking (Reserved → Sold)
        /// Endpoint: POST /api/internal/showtimes/{id}/confirm-booking
        /// Auth: X-Api-Key
        /// </summary>
        public async Task<bool> ConfirmBookingAsync(
            int showtimeId,
            ConfirmBookingRequestDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "💰 [INTERNAL] Confirming Booking {BookingId} in Showtime {ShowtimeId} ({Count} seats)",
                    dto.BookingId, showtimeId, dto.SeatIds.Count);

                var content = new StringContent(
                    JsonSerializer.Serialize(dto),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"/api/internal/showtimes/{showtimeId}/confirm-booking",
                    content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning(
                        "⚠️ Failed to confirm booking: {StatusCode} - {Error}",
                        response.StatusCode, errorContent);

                    return false;
                }

                _logger.LogInformation(
                    "✅ Successfully confirmed Booking {BookingId} ({Count} seats sold)",
                    dto.BookingId, dto.SeatIds.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error confirming booking {BookingId}", dto.BookingId);
                return false;
            }
        }

        // ===== API #6: CANCEL BOOKING (INTERNAL) =====

        /// <summary>
        /// [INTERNAL] Cancel booking (Sold → Available)
        /// Endpoint: POST /api/internal/showtimes/{id}/cancel-booking
        /// Auth: X-Api-Key
        /// </summary>
        public async Task<bool> CancelBookingAsync(
            int showtimeId,
            CancelBookingRequestDto dto)
        {
            try
            {
                _logger.LogInformation(
                    "🔙 [INTERNAL] Canceling Booking {BookingId} in Showtime {ShowtimeId} ({Count} seats)",
                    dto.BookingId, showtimeId, dto.SeatIds.Count);

                var content = new StringContent(
                    JsonSerializer.Serialize(dto),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"/api/internal/showtimes/{showtimeId}/cancel-booking",
                    content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning(
                        "⚠️ Failed to cancel booking: {StatusCode} - {Error}",
                        response.StatusCode, errorContent);

                    return false;
                }

                _logger.LogInformation(
                    "✅ Successfully canceled Booking {BookingId} ({Count} seats released)",
                    dto.BookingId, dto.SeatIds.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error canceling booking {BookingId}", dto.BookingId);
                return false;
            }
        }

        // ===== API #7: GET SHOWTIME INFO (PUBLIC) =====

        /// <summary>
        /// [PUBLIC] Lấy thông tin showtime detail
        /// Endpoint: GET /api/showtimes/{id}
        /// Auth: Không bắt buộc
        /// </summary>
        public async Task<ShowtimeInfoDto?> GetShowtimeInfoAsync(int showtimeId)
        {
            try
            {
                _logger.LogInformation(
                    "📋 [PUBLIC] Getting Showtime info for {ShowtimeId}",
                    showtimeId);

                var response = await _httpClient.GetAsync(
                    $"/api/showtimes/{showtimeId}");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "⚠️ ShowtimeService returned {StatusCode} for Showtime {ShowtimeId}",
                        response.StatusCode, showtimeId);

                    return null;
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<ShowtimeInfoDto>>();

                if (apiResponse?.Data == null)
                {
                    _logger.LogWarning("⚠️ ShowtimeService returned null data");
                    return null;
                }

                _logger.LogInformation(
                    "✅ Retrieved Showtime info: {Title} at {Cinema}",
                    apiResponse.Data.MovieTitle, apiResponse.Data.CinemaName);

                return apiResponse.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting showtime info");
                return null;
            }
        }


        // ShowtimeApiClient.cs implementation
        public async Task<List<int>> GetReservedSeatIdsByUserAsync(
            int showtimeId,
            string userId)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [INTERNAL] Getting reserved seats for User {UserId} in Showtime {ShowtimeId}",
                    userId, showtimeId);

                var response = await _httpClient.GetAsync(
                    $"/api/internal/showtimes/{showtimeId}/user/{userId}/reservations");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "⚠️ Failed to get reserved seats: {StatusCode}",
                        response.StatusCode);

                    return new List<int>();
                }

                var apiResponse = await response.Content
                    .ReadFromJsonAsync<ApiResponse<List<int>>>();

                return apiResponse?.Data ?? new List<int>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting reserved seats");
                return new List<int>();
            }
        }


        public async Task<bool> ResetReservationTimerAsync(
            int showtimeId,
            List<int> seatIds,
            int newMinutes,
            string userId)
        {
            try
            {
                _logger.LogInformation(
                    "⏱️ [INTERNAL] Resetting timer to {Minutes} min for {Count} seats",
                    newMinutes, seatIds.Count);

                var requestBody = new
                {
                    seatIds,
                    newMinutes,
                    userId
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"/api/internal/showtimes/{showtimeId}/reset-timer",
                    content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "⚠️ Failed to reset timer: {StatusCode}",
                        response.StatusCode);
                    return false;
                }

                _logger.LogInformation("✅ Timer reset successfully");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error resetting timer");
                return false;
            }
        }

        // ===== HELPER CLASS: API RESPONSE WRAPPER =====

        /// <summary>
        /// Generic wrapper cho ShowtimeService API responses
        /// </summary>
        private class ApiResponse<T>
        {
            public bool Success { get; set; }
            public string? Message { get; set; }
            public T? Data { get; set; }
            public List<string>? Errors { get; set; }
        }
    }
}