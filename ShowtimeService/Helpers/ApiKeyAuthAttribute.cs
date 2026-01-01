using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ShowtimeService.Helpers
{
    /// <summary>
    /// Custom Attribute xác thực API Key cho Internal APIs
    /// Kiểm tra header: X-Api-Key
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ApiKeyAuthAttribute : Attribute, IAsyncActionFilter
    {
        private const string API_KEY_HEADER_NAME = "X-Api-Key";

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            // ===== STEP 1: Lấy API Key từ Header =====
            if (!context.HttpContext.Request.Headers.TryGetValue(API_KEY_HEADER_NAME, out var extractedApiKey))
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    success = false,
                    message = "API Key không được tìm thấy trong header X-Api-Key"
                });
                return;
            }

            // ===== STEP 2: Lấy API Key từ Configuration =====
            var configuration = context.HttpContext.RequestServices
                .GetRequiredService<IConfiguration>();

            var validApiKey = configuration["InternalApiSettings:ApiKey"];

            if (string.IsNullOrWhiteSpace(validApiKey))
            {
                // Fallback: Sử dụng API Key của ExternalServices nếu chưa config riêng
                validApiKey = configuration["ExternalServices:MovieService:ApiKey"];
            }

            // ===== STEP 3: Validate API Key =====
            if (string.IsNullOrWhiteSpace(extractedApiKey) || 
                !string.Equals(extractedApiKey, validApiKey, StringComparison.Ordinal))
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILogger<ApiKeyAuthAttribute>>();

                logger.LogWarning(
                    "❌ [INTERNAL API] Unauthorized access attempt with invalid API Key from {IP}",
                    context.HttpContext.Connection.RemoteIpAddress);

                context.Result = new UnauthorizedObjectResult(new
                {
                    success = false,
                    message = "API Key không hợp lệ. Chỉ Internal Services mới được phép truy cập."
                });
                return;
            }

            // ===== STEP 4: Log Success =====
            var successLogger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<ApiKeyAuthAttribute>>();

            successLogger.LogInformation(
                "✅ [INTERNAL API] Authenticated request from {IP} to {Path}",
                context.HttpContext.Connection.RemoteIpAddress,
                context.HttpContext.Request.Path);

            await next();
        }
    }
}