using System;
using System.ComponentModel.DataAnnotations;

namespace MovieService.Models
{
    public class MovieImage
    {
        public int ImageId { get; set; }
        
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        [Required]
        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;
        
        [Required]
        [MaxLength(20)]
        public string ImageType { get; set; } = "Poster"; // Poster, Backdrop, Still
        
        public int DisplayOrder { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}