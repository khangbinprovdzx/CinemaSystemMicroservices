using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.MovieImage
{
    public class UploadImageDto
    {
        [Required]
        [Url]
        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;
        
        [Required]
        [RegularExpression("Poster|Backdrop|Still")]
        public string ImageType { get; set; } = "Poster";
        
        public int DisplayOrder { get; set; } = 0;
    }
}