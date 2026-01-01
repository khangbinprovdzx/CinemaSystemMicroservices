using System;
using System.ComponentModel.DataAnnotations;

namespace MovieService.Models
{
    public class Review
    {
        public int ReviewId { get; set; }
        
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public int UserId { get; set; } // từ UserService
        
        [Range(1, 5)]
        public int Rating { get; set; } // 1-5
        
        [MaxLength(1000)]
        public string? Comment { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        
        public bool IsVerified { get; set; } = false; // đã xem phim chưa
        public bool IsDeleted { get; set; } = false;
        
        // Likes/helpful count
        public int HelpfulCount { get; set; } = 0;
    }
}