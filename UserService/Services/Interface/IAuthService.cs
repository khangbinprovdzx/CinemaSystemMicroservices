using UserService.DTOs;

namespace UserService.Services.Interface
{
    public interface IAuthService
    {
        Task<AuthResponseDto?> RegisterAsync(RegisterDto registerDto);
        Task<AuthResponseDto?> LoginAsync(LoginDto loginDto);
        Task<AuthResponseDto?> RegisterStaffAsync(RegisterDto registerDto);
    }
}