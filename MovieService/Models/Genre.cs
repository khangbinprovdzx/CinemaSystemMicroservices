using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MovieService.Models
{
    public class Genre
    {
        public int GenreId { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(200)]
        public string? Description { get; set; }

        public ICollection<MovieGenre> MovieGenres { get; set; } = new List<MovieGenre>();
    }
}