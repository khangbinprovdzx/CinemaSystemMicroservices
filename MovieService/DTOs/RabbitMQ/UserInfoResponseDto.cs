namespace MovieService.DTOs.RabbitMQ
{
    /// <summary>
    /// Response trả về từ UserService -> MovieService qua RabbitMQ
    /// </summary>
    public class UserInfoResponseDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Avatar { get; set; }
    }
}