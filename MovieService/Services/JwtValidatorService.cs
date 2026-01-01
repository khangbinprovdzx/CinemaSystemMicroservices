using System.Net.Http.Headers;
using System.Text.Json;

namespace MovieService.Services
{
    public class JwtValidatorService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<JwtValidatorService> _logger;

        public JwtValidatorService(HttpClient httpClient, ILogger<JwtValidatorService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<(bool IsValid, string? Role)> ValidateTokenAsync(string token)
        {
            try
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var response = await _httpClient.GetAsync("/api/user/validate-token");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Token validation failed: {StatusCode}", response.StatusCode);
                    return (false, null);
                }

                var content = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;

                bool success = root.GetProperty("success").GetBoolean();
                if (!success) return (false, null);

                string? role = root.GetProperty("data").GetProperty("role").GetString();
                return (true, role);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating token");
                return (false, null);
            }
        }
    }
}
