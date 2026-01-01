using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace GatewayAPI.Middleware
{
    public class JwtAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;
        private readonly ILogger<JwtAuthenticationMiddleware> _logger;

        // Danh sách endpoints KHÔNG cần token
        private static readonly HashSet<string> PublicEndpoints = new(StringComparer.OrdinalIgnoreCase)
        {
            "/api/auth/register",
            "/api/auth/login"
        };

        // Danh sách prefixes KHÔNG cần token
        private static readonly List<string> PublicPrefixes = new()
        {
            "/api/movies",
            "/api/genres",
            "/api/persons",
            "/api/cinemas",
            "/api/rooms",
            "/api/seat-types",
            "/api/showtimes"
        };

        public JwtAuthenticationMiddleware(
            RequestDelegate next,
            IConfiguration configuration,
            ILogger<JwtAuthenticationMiddleware> logger)
        {
            _next = next;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? string.Empty;
            var method = context.Request.Method;

            // ✅ Bỏ qua /api/internal/** (dùng API Key riêng)
            if (path.StartsWith("/api/internal", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            // ✅ Kiểm tra xem có phải public endpoint không
            bool isPublic = IsPublicEndpoint(path, method);

            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();

            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                if (!isPublic)
                {
                    _logger.LogWarning("Missing or invalid Authorization header for: {Path}", path);
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new 
                    { 
                        success = false, 
                        message = "Token không được cung cấp" 
                    });
                    return;
                }

                // Public endpoint không cần token
                await _next(context);
                return;
            }

            // ✅ Extract token
            var token = authHeader.Substring("Bearer ".Length).Trim();

            try
            {
                // ✅ Validate JWT token
                var principal = ValidateToken(token);

                if (principal == null)
                {
                    _logger.LogWarning("Invalid token for: {Path}", path);
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new 
                    { 
                        success = false, 
                        message = "Token không hợp lệ hoặc đã hết hạn" 
                    });
                    return;
                }

                // ✅ Extract claims
                var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                    ?? principal.FindFirst("sub")?.Value;
                var email = principal.FindFirst(ClaimTypes.Email)?.Value 
                    ?? principal.FindFirst("email")?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value 
                    ?? principal.FindFirst("role")?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("Token missing userId claim");
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new 
                    { 
                        success = false, 
                        message = "Token không chứa thông tin người dùng" 
                    });
                    return;
                }

                // ✅ Kiểm tra role cho /api/admin/** và /api/staff/**
                if (path.StartsWith("/api/admin", StringComparison.OrdinalIgnoreCase))
                {
                    if (role != "Admin")
                    {
                        _logger.LogWarning("User {UserId} with role {Role} tried to access admin endpoint: {Path}", 
                            userId, role ?? "NULL", path);
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(new 
                        { 
                            success = false, 
                            message = "Bạn không có quyền truy cập endpoint này" 
                        });
                        return;
                    }
                }

                if (path.StartsWith("/api/staff", StringComparison.OrdinalIgnoreCase))
                {
                    if (role != "Staff" && role != "Admin")
                    {
                        _logger.LogWarning("User {UserId} with role {Role} tried to access staff endpoint: {Path}", 
                            userId, role ?? "NULL", path);
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(new 
                        { 
                            success = false, 
                            message = "Bạn không có quyền truy cập endpoint này" 
                        });
                        return;
                    }
                }

                // ✅ Inject user info vào headers để microservices đọc
                context.Request.Headers["X-User-Id"] = userId;
                context.Request.Headers["X-User-Email"] = email ?? string.Empty;
                context.Request.Headers["X-User-Role"] = role ?? "Customer";

                // ✅ Set HttpContext.User để Ocelot có thể dùng
                context.User = principal;

                _logger.LogInformation("✅ Authenticated user {UserId} ({Role}) accessing {Path}", 
                    userId, role, path);

                await _next(context);
            }
            catch (SecurityTokenExpiredException)
            {
                _logger.LogWarning("Expired token for: {Path}", path);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    success = false, 
                    message = "Token đã hết hạn" 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Token validation error for: {Path}", path);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    success = false, 
                    message = "Token không hợp lệ" 
                });
            }
        }

        private ClaimsPrincipal? ValidateToken(string token)
        {
            var jwtKey = _configuration["Jwt:Key"];
            var jwtIssuer = _configuration["Jwt:Issuer"];
            var jwtAudience = _configuration["Jwt:Audience"];

            if (string.IsNullOrEmpty(jwtKey))
            {
                _logger.LogError("JWT Key is not configured");
                return null;
            }

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(jwtKey);

            try
            {
                var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtIssuer,
                    ValidAudience = jwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.FromMinutes(5)
                }, out SecurityToken validatedToken);

                return principal;
            }
            catch
            {
                return null;
            }
        }

        private bool IsPublicEndpoint(string path, string method)
        {
            // Kiểm tra exact match
            if (PublicEndpoints.Contains(path))
                return true;

            // Kiểm tra prefixes - chỉ GET methods là public
            if (method.Equals("GET", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var prefix in PublicPrefixes)
                {
                    if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            // POST /api/showtimes cần token (đặt vé)
            // POST /api/movies, /api/reviews, /api/favorites đều cần token

            return false;
        }
    }
}