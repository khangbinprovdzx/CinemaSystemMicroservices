using MovieService.DTOs.RabbitMQ;
using MovieService.Services.Interfaces;

namespace MovieService.Services
{
    public class UserServiceClient : IUserServiceClient
    {
        private readonly RabbitMQService _rabbitMQService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UserServiceClient> _logger;

        public UserServiceClient(
            RabbitMQService rabbitMQService, 
            IConfiguration configuration,
            ILogger<UserServiceClient> logger)
        {
            _rabbitMQService = rabbitMQService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<Dictionary<int, UserInfoResponseDto>> GetUsersInfoAsync(List<int> userIds)
        {
            if (userIds == null || !userIds.Any())
                return new Dictionary<int, UserInfoResponseDto>();

            try
            {
                var queueName = _configuration["RabbitMQ:UserInfoQueue"] ?? "user_info_queue";
                
                var request = new UserInfoRequestDto { UserIds = userIds.Distinct().ToList() };
                
                var response = await _rabbitMQService.CallAsync<UserInfoRequestDto, List<UserInfoResponseDto>>(
                    queueName, 
                    request,
                    timeoutSeconds: 10
                );

                if (response == null || !response.Any())
                {
                    _logger.LogWarning($"⚠️ No user info returned from UserService for {userIds.Count} users");
                    return new Dictionary<int, UserInfoResponseDto>();
                }

                var result = response.ToDictionary(u => u.UserId, u => u);
                _logger.LogInformation($"✅ Retrieved info for {result.Count}/{userIds.Count} users");
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Error getting user info from UserService");
                return new Dictionary<int, UserInfoResponseDto>();
            }
        }
    }
}