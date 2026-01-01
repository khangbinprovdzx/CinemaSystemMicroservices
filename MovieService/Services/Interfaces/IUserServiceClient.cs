using MovieService.DTOs.RabbitMQ;

namespace MovieService.Services.Interfaces
{
    public interface IUserServiceClient
    {
        Task<Dictionary<int, UserInfoResponseDto>> GetUsersInfoAsync(List<int> userIds);
    }
}