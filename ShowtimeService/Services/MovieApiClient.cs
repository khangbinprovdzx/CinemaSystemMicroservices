using System;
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
    /// HTTP Client gọi MovieService Internal APIs
    /// IMPROVED: Better error handling, cleaner code
    /// </summary>
    public class MovieApiClient : IMovieApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<MovieApiClient> _logger;

        public MovieApiClient(
            HttpClient httpClient,
            ILogger<MovieApiClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        /// <summary>
        /// Lấy thông tin phim từ MovieService
        /// </summary>
        public async Task<MovieInfoDto?> GetMovieInfoAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("🎬 Calling MovieService GET /api/internal/movies/{MovieId}/info", movieId);

                var response = await _httpClient.GetAsync($"/api/internal/movies/{movieId}/info");

                // ✅ Xử lý các HTTP status codes khác nhau
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Movie not found: {MovieId}", movieId);
                    return null;
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError("❌ Unauthorized - API Key invalid for MovieService");
                    throw new ExternalServiceException("MovieService", 401, "API Key không hợp lệ");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    
                    _logger.LogError(
                        "MovieService returned {StatusCode} for movie {MovieId}. Error: {Error}", 
                        statusCode, movieId, errorContent);
                    
                    throw new ExternalServiceException(
                        "MovieService", 
                        statusCode, 
                        $"MovieService trả về lỗi {statusCode}");
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<MovieInfoDto>>();

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    _logger.LogWarning("MovieService returned empty/unsuccessful response for movie {MovieId}", movieId);
                    return null;
                }

                _logger.LogInformation(
                    "✅ Successfully retrieved movie: {MovieId} - {Title} ({Duration}min)", 
                    movieId, apiResponse.Data.Title, apiResponse.Data.Duration);

                return apiResponse.Data;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError("⏱️ Timeout calling MovieService for movie {MovieId}", movieId);
                throw new ExternalServiceException("MovieService", "Request timeout khi gọi MovieService", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "🔌 Network error calling MovieService for movie {MovieId}", movieId);
                throw new ExternalServiceException("MovieService", "Lỗi kết nối tới MovieService", ex);
            }
            catch (ExternalServiceException)
            {
                throw; // Re-throw custom exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error calling MovieService for movie {MovieId}", movieId);
                throw new ExternalServiceException("MovieService", "Lỗi không xác định khi gọi MovieService", ex);
            }
        }

        /// <summary>
        /// Validate phim có tồn tại và đang NowShowing không
        /// </summary>
        public async Task<bool> ValidateMovieAsync(int movieId)
        {
            try
            {
                _logger.LogInformation("🔍 Validating movie with MovieService: {MovieId}", movieId);

                var response = await _httpClient.GetAsync($"/api/internal/movies/{movieId}/validate");

                // ✅ Xử lý các status codes
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Movie not found during validation: {MovieId}", movieId);
                    return false;
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.LogError("❌ Unauthorized - API Key invalid for MovieService");
                    throw new ExternalServiceException("MovieService", 401, "API Key không hợp lệ");
                }

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    
                    _logger.LogError(
                        "MovieService validation returned {StatusCode} for movie {MovieId}. Error: {Error}", 
                        statusCode, movieId, errorContent);
                    
                    throw new ExternalServiceException(
                        "MovieService", 
                        statusCode, 
                        $"MovieService trả về lỗi {statusCode} khi validate");
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<MovieValidationDto>>();

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    _logger.LogWarning("MovieService returned invalid validation response for movie {MovieId}", movieId);
                    return false;
                }

                var isValid = apiResponse.Data.Exists && apiResponse.Data.IsActive;

                _logger.LogInformation(
                    "✅ Movie validation: {MovieId} = {IsValid} (Status: {Status}, Message: {Message})", 
                    movieId, isValid, apiResponse.Data.Status, apiResponse.Data.ValidationMessage);

                return isValid;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError("⏱️ Timeout validating movie {MovieId}", movieId);
                throw new ExternalServiceException("MovieService", "Request timeout khi validate movie", ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "🔌 Network error validating movie {MovieId}", movieId);
                throw new ExternalServiceException("MovieService", "Lỗi kết nối khi validate movie", ex);
            }
            catch (ExternalServiceException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unexpected error validating movie {MovieId}", movieId);
                throw new ExternalServiceException("MovieService", "Lỗi không xác định khi validate movie", ex);
            }
        }
    }

    /// <summary>
    /// DTO cho MovieService validation response
    /// </summary>
    public class MovieValidationDto
    {
        public int MovieId { get; set; }
        public bool Exists { get; set; }
        public bool IsActive { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ValidationMessage { get; set; } = string.Empty;
    }
}