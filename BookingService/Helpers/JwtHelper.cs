using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace BookingService.Helpers
{
    /// <summary>
    /// Helper class để lấy thông tin từ HttpContext.User (đã được Gateway/Middleware set)
    /// </summary>
    public static class JwtHelper
    {
        /// <summary>
        /// Lấy UserId từ HttpContext.User (ClaimTypes.NameIdentifier)
        /// </summary>
        public static string? GetUserId(HttpContext httpContext)
        {
            return httpContext.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? httpContext.User?.FindFirst("sub")?.Value;
        }

        /// <summary>
        /// Lấy Email từ HttpContext.User
        /// </summary>
        public static string? GetUserEmail(HttpContext httpContext)
        {
            return httpContext.User?.FindFirst(ClaimTypes.Email)?.Value
                ?? httpContext.User?.FindFirst("email")?.Value;
        }

        /// <summary>
        /// Lấy Role từ HttpContext.User
        /// </summary>
        public static string? GetUserRole(HttpContext httpContext)
        {
            return httpContext.User?.FindFirst(ClaimTypes.Role)?.Value
                ?? httpContext.User?.FindFirst("role")?.Value;
        }

        /// <summary>
        /// ✅ GIỮ LẠI: Lấy JWT Token từ Authorization header
        /// Dùng để forward token sang ShowtimeService
        /// </summary>
        public static string? GetJwtToken(HttpContext httpContext)
        {
            var authHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();

            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                return null;
            }

            return authHeader.Substring("Bearer ".Length).Trim();
        }

        /// <summary>
        /// Kiểm tra user có role cụ thể không
        /// </summary>
        public static bool HasRole(HttpContext httpContext, string role)
        {
            var userRole = GetUserRole(httpContext);
            return !string.IsNullOrEmpty(userRole) && 
                   userRole.Equals(role, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kiểm tra user có phải Admin không
        /// </summary>
        public static bool IsAdmin(HttpContext httpContext)
        {
            return HasRole(httpContext, "Admin");
        }

        /// <summary>
        /// Kiểm tra user có phải Staff không (Staff hoặc Admin)
        /// </summary>
        public static bool IsStaff(HttpContext httpContext)
        {
            var role = GetUserRole(httpContext);
            return role == "Staff" || role == "Admin";
        }

        /// <summary>
        /// Kiểm tra user đã authenticated chưa
        /// </summary>
        public static bool IsAuthenticated(HttpContext httpContext)
        {
            return httpContext.User?.Identity?.IsAuthenticated ?? false;
        }
    }
}