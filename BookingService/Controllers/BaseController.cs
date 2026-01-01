using Microsoft.AspNetCore.Mvc;
using BookingService.Helpers;
using BookingService.DTOs.Common;

namespace BookingService.Controllers
{
    /// <summary>
    /// Base controller với các helper methods chung
    /// </summary>
    [ApiController]
    public abstract class BaseController : ControllerBase
    {
        /// <summary>
        /// Lấy UserId từ JWT token
        /// </summary>
        protected string? GetUserId()
        {
            return JwtHelper.GetUserId(HttpContext);
        }

        /// <summary>
        /// Lấy User Email từ JWT token
        /// </summary>
        protected string? GetUserEmail()
        {
            return JwtHelper.GetUserEmail(HttpContext);
        }

        /// <summary>
        /// Lấy User Role từ JWT token
        /// </summary>
        protected string? GetUserRole()
        {
            return JwtHelper.GetUserRole(HttpContext);
        }

        /// <summary>
        /// Kiểm tra user đã authenticated chưa
        /// </summary>
        protected bool IsAuthenticated()
        {
            return JwtHelper.IsAuthenticated(HttpContext);
        }

        /// <summary>
        /// Kiểm tra user có phải Staff không
        /// </summary>
        protected bool IsStaff()
        {
            return JwtHelper.IsStaff(HttpContext);
        }

        /// <summary>
        /// Kiểm tra user có phải Admin không
        /// </summary>
        protected bool IsAdmin()
        {
            return JwtHelper.IsAdmin(HttpContext);
        }

        /// <summary>
        /// Helper: Trả về success response
        /// </summary>
        protected IActionResult SuccessResponse<T>(T data, string message = "Success")
        {
            return Ok(ApiResponseDto<T>.SuccessResponse(data, message));
        }

        /// <summary>
        /// Helper: Trả về error response
        /// </summary>
        protected IActionResult ErrorResponse(string message, int statusCode = 400)
        {
            return StatusCode(statusCode, ApiResponseDto<object>.FailResponse(message));
        }

        /// <summary>
        /// Helper: Trả về Unauthorized nếu không có userId
        /// </summary>
        protected IActionResult RequireAuthentication()
        {
            if (!IsAuthenticated() || string.IsNullOrEmpty(GetUserId()))
            {
                return Unauthorized(ApiResponseDto<object>.FailResponse("Unauthorized - Vui lòng đăng nhập"));
            }
            return null!; // Không có lỗi
        }

        /// <summary>
        /// Helper: Trả về Forbidden nếu không phải Staff
        /// </summary>
        protected IActionResult RequireStaffRole()
        {
            var authCheck = RequireAuthentication();
            if (authCheck != null) return authCheck;

            if (!IsStaff())
            {
                return StatusCode(403, ApiResponseDto<object>.FailResponse("Forbidden - Chỉ Staff/Admin mới có quyền"));
            }
            return null!; // Không có lỗi
        }

        /// <summary>
        /// Helper: Trả về Forbidden nếu không phải Admin
        /// </summary>
        protected IActionResult RequireAdminRole()
        {
            var authCheck = RequireAuthentication();
            if (authCheck != null) return authCheck;

            if (!IsAdmin())
            {
                return StatusCode(403, ApiResponseDto<object>.FailResponse("Forbidden - Chỉ Admin mới có quyền"));
            }
            return null!; // Không có lỗi
        }
    }
}