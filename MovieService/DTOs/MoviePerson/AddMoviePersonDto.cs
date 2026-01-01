using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.MoviePerson
{
    public class AddMoviePersonDto
    {
        [Required]
        public int PersonId { get; set; }
        
        [Required]
        [RegularExpression("Director|Actor|Producer|Writer")]
        public string Role { get; set; } = "Actor";
        
        [MaxLength(200)]
        public string? CharacterName { get; set; }
        
        public int DisplayOrder { get; set; } = 0;
    }
}