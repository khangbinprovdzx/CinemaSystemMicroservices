using UserService.Models;

namespace UserService.Repositories.Interface
{
    public interface IUserRepository
    {
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByIdAsync(int userId);
        Task<bool> EmailExistsAsync(string email);
        Task<User> CreateUserAsync(User user);
        Task<(List<User> users, int totalCount)> GetAllUsersAsync(int page, int pageSize);
        Task<bool> SaveChangesAsync();
    }
}