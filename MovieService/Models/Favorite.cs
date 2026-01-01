using System;

namespace MovieService.Models
{
    public class Favorite
    {
        public int FavoriteId { get; set; }
        
        public int UserId { get; set; } // từ UserService
        
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}