using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.Person
{
    public class UpdatePersonDto
    {
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(2000)]
        public string? Bio { get; set; }
        
        [Url]
        [MaxLength(500)]
        public string? PhotoUrl { get; set; }
        
        public DateTime? DateOfBirth { get; set; }
        
        [MaxLength(100)]
        public string? Nationality { get; set; }
    }
}