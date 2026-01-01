namespace MovieService.DTOs.Review
{
    public class ReviewDto
    {
        public int ReviewId { get; set; }
        public int MovieId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty; // Từ UserService
        public string? UserAvatar { get; set; } // Từ UserService
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsVerified { get; set; }
        public int HelpfulCount { get; set; }
        public bool IsHelpfulByCurrentUser { get; set; } = false; // Check từ client
    }
}