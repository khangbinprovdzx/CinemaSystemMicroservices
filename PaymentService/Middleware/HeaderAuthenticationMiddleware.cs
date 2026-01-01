using System.Security.Claims;

namespace PaymentService.Middleware
{
    /// <summary>
    /// Middleware đọc user info từ headers (đã được Gateway inject)
    /// THAY THẾ cho JwtValidationMiddleware cũ
    /// </summary>
    public class HeaderAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<HeaderAuthenticationMiddleware> _logger;

        public HeaderAuthenticationMiddleware(
            RequestDelegate next,
            ILogger<HeaderAuthenticationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // ✅ Đọc headers từ Gateway
            var userId = context.Request.Headers["X-User-Id"].FirstOrDefault();
            var email = context.Request.Headers["X-User-Email"].FirstOrDefault();
            var role = context.Request.Headers["X-User-Role"].FirstOrDefault();

            // ✅ Nếu có thông tin user, gắn vào HttpContext.User
            if (!string.IsNullOrEmpty(userId))
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, userId),
                    new Claim("UserId", userId),  // ✅ Thêm claim "UserId" cho JwtHelper
                    new Claim(ClaimTypes.Email, email ?? string.Empty),
                    new Claim(ClaimTypes.Role, role ?? "User")
                };

                var identity = new ClaimsIdentity(claims, "GatewayAuth");
                context.User = new ClaimsPrincipal(identity);

                _logger.LogInformation(
                    "✅ User authenticated via Gateway: UserId={UserId}, Email={Email}, Role={Role} - Path={Path}", 
                    userId, email, role, context.Request.Path);
            }
            else
            {
                // Public endpoint hoặc chưa login
                _logger.LogDebug("No user headers found for {Path} - treating as public/anonymous", 
                    context.Request.Path);
            }

            await _next(context);
        }
    }
}