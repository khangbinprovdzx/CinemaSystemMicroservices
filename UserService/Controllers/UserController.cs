using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserService.DTOs;
using UserService.Services.Interface;

namespace UserService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Lấy thông tin profile của user hiện tại (token)
        /// </summary>
        [HttpGet("profile")]
        [Authorize]
        public async Task<IActionResult> GetProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { success = false, message = "Token không hợp lệ" });
            }

            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
            }

            return Ok(new { success = true, data = user });
        }

        /// <summary>
        /// Lấy thông tin user theo ID (dành cho Admin hoặc internal microservices)
        /// </summary>
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> GetUserById(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
            }

            return Ok(new { success = true, data = user });
        }

        /// <summary>
        /// Cập nhật thông tin profile
        /// </summary>
        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateUserDto updateDto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { success = false, message = "Token không hợp lệ" });
            }

            var result = await _userService.UpdateUserAsync(userId, updateDto);
            if (!result)
            {
                return BadRequest(new { success = false, message = "Cập nhật thất bại" });
            }

            return Ok(new { success = true, message = "Cập nhật thành công" });
        }

        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        [HttpPut("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { success = false, message = "Token không hợp lệ" });
            }

            var result = await _userService.ChangePasswordAsync(userId, changePasswordDto);
            if (!result)
            {
                return BadRequest(new { success = false, message = "Đổi mật khẩu thất bại. Vui lòng kiểm tra mật khẩu cũ" });
            }

            return Ok(new { success = true, message = "Đổi mật khẩu thành công" });
        }

        /// <summary>
        /// Admin: Lấy danh sách tất cả user (có phân trang)
        /// </summary>
        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            var users = await _userService.GetAllUsersAsync(page, pageSize);
            return Ok(new { success = true, data = users });
        }

        /// <summary>
        /// Admin: Kích hoạt/vô hiệu hóa user
        /// </summary>
        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateUserStatus(int id, [FromBody] UpdateStatusDto statusDto)
        {
            var result = await _userService.UpdateUserStatusAsync(id, statusDto.IsActive);
            if (!result)
            {
                return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
            }

            return Ok(new { success = true, message = $"Đã {(statusDto.IsActive ? "kích hoạt" : "vô hiệu hóa")} tài khoản" });
        }

        /// <summary>
        /// Admin: Xóa user (soft delete)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var result = await _userService.DeleteUserAsync(id);
            if (!result)
            {
                return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
            }

            return Ok(new { success = true, message = "Xóa người dùng thành công" });
        }

        /// <summary>
        /// INTERNAL: Validate token và trả về user info (cho microservices khác)
        /// </summary>
        [HttpGet("validate-token")]
        [Authorize]
        public IActionResult ValidateToken()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            return Ok(new
            {
                success = true,
                data = new
                {
                    userId = userId,
                    email = email,
                    role = role,
                    isAuthenticated = true
                }
            });
        }

        /// <summary>
        /// INTERNAL: Lấy user by email (cho microservices khác)
        /// </summary>
        [HttpGet("by-email/{email}")]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> GetUserByEmail(string email)
        {
            var user = await _userService.GetUserByEmailAsync(email);
            if (user == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy người dùng" });
            }

            return Ok(new { success = true, data = user });
        }
    }
}