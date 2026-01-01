using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserService.DTOs;
using UserService.Services;
using UserService.Services.Interface;

namespace UserService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu không hợp lệ",
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });
            }

            var result = await _authService.RegisterAsync(registerDto);

            if (result == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email đã tồn tại trong hệ thống"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Đăng ký thành công",
                data = result
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu không hợp lệ",
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });
            }

            var result = await _authService.LoginAsync(loginDto);

            if (result == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Email hoặc mật khẩu không chính xác"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Đăng nhập thành công",
                data = result
            });
        }

        [HttpPost("register-staff")]
        [Authorize(Roles = "Admin")] 
        public async Task<IActionResult> RegisterStaff([FromBody] RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu không hợp lệ",
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });
            }

            var result = await _authService.RegisterStaffAsync(registerDto);

            if (result == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email đã tồn tại trong hệ thống"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Đăng ký tài khoản Staff thành công",
                data = result
            });
        }
    }
}