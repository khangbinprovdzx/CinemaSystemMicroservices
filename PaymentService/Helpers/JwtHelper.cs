using System.Security.Claims;

namespace PaymentService.Helpers
{
    /// <summary>
    /// Helper để lấy thông tin user từ JWT claims
    /// </summary>
    public static class JwtHelper
    {
        public static string? GetUserId(HttpContext httpContext)
        {
            return httpContext.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? httpContext.User?.FindFirst("sub")?.Value;
        }

        public static string? GetUserEmail(HttpContext httpContext)
        {
            return httpContext.User?.FindFirst(ClaimTypes.Email)?.Value
                ?? httpContext.User?.FindFirst("email")?.Value;
        }

        public static string? GetUserRole(HttpContext httpContext)
        {
            return httpContext.User?.FindFirst(ClaimTypes.Role)?.Value
                ?? httpContext.User?.FindFirst("role")?.Value;
        }

        public static bool IsAdmin(HttpContext httpContext)
        {
            var role = GetUserRole(httpContext);
            return role == "Admin";
        }

        public static bool IsStaff(HttpContext httpContext)
        {
            var role = GetUserRole(httpContext);
            return role == "Staff" || role == "Admin";
        }

        public static bool IsAuthenticated(HttpContext httpContext)
        {
            return httpContext.User?.Identity?.IsAuthenticated ?? false;
        }
    }
}