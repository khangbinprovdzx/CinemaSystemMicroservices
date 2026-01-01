using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.Movie
{
    public class CreateMovieDto
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(2000)]
        public string? Description { get; set; }
        
        [Required]
        [Range(1, 600, ErrorMessage = "Duration must be between 1 and 600 minutes")]
        public int Duration { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string Language { get; set; } = string.Empty;
        
        [Required]
        public DateTime ReleaseDate { get; set; }
        
        [Required]
        [RegularExpression("^(ComingSoon|NowShowing|Ended)$", ErrorMessage = "Status must be ComingSoon, NowShowing, or Ended")]
        public string Status { get; set; } = "ComingSoon";
        
        [Url]
        [MaxLength(500)]
        public string? PosterUrl { get; set; }
        
        [Url]
        [MaxLength(500)]
        public string? TrailerUrl { get; set; }
        
        [Required]
        [RegularExpression("^(G|PG|PG-13|R|NC-17)$", ErrorMessage = "Rating must be G, PG, PG-13, R, or NC-17")]
        public string Rating { get; set; } = "G";
        
        [Required]
        [MaxLength(100)]
        public string Country { get; set; } = string.Empty;
        
        // Danh sách GenreId
        public List<int> GenreIds { get; set; } = new List<int>();
    }
}