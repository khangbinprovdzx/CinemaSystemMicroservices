using UserService.DTOs;

namespace UserService.Services.Interface
{
    public interface IUserService
    {
        Task<UserResponseDto?> GetUserByIdAsync(int userId);
        Task<UserResponseDto?> GetUserByEmailAsync(string email);
        Task<PagedResultDto<UserResponseDto>> GetAllUsersAsync(int page, int pageSize);
        Task<bool> UpdateUserAsync(int userId, UpdateUserDto updateDto);
        Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto changePasswordDto);
        Task<bool> UpdateUserStatusAsync(int userId, bool isActive);
        Task<bool> DeleteUserAsync(int userId);
    }
}