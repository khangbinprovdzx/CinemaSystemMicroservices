using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.Genre
{
    public class UpdateGenreDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(200)]
        public string? Description { get; set; }
    }
}