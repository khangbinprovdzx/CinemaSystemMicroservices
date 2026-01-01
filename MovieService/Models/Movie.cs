using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MovieService.Models
{
    public class Movie
    {
        public int MovieId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(2000)]
        public string? Description { get; set; }
        
        public int Duration { get; set; } // phút
        
        [Required]
        [MaxLength(50)]
        public string Language { get; set; } = string.Empty;
        
        public DateTime ReleaseDate { get; set; }
        
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "ComingSoon"; // ComingSoon, NowShowing, Ended
        
        [MaxLength(500)]
        public string? PosterUrl { get; set; }
        
        [MaxLength(500)]
        public string? TrailerUrl { get; set; }
        
        [Required]
        [MaxLength(10)]
        public string Rating { get; set; } = "G"; // G, PG, PG-13, R, NC-17
        
        [Required]
        [MaxLength(100)]
        public string Country { get; set; } = string.Empty;
        
        public double AverageRating { get; set; } = 0.0;
        public int TotalReviews { get; set; } = 0;
        public int ViewCount { get; set; } = 0;
        
        // Audit fields
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation properties
        public ICollection<MovieGenre> MovieGenres { get; set; } = new List<MovieGenre>();
        public ICollection<MoviePerson> MoviePersons { get; set; } = new List<MoviePerson>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<MovieImage> MovieImages { get; set; } = new List<MovieImage>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    }
}