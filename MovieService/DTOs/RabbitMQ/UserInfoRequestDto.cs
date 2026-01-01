namespace MovieService.DTOs.RabbitMQ
{
    /// <summary>
    /// Request gửi từ MovieService -> UserService qua RabbitMQ
    /// </summary>
    public class UserInfoRequestDto
    {
        public List<int> UserIds { get; set; } = new List<int>();
    }
}