using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.MovieImage
{
    public class UpdateImageDto
    {
        [Url]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }
        
        [RegularExpression("Poster|Backdrop|Still")]
        public string? ImageType { get; set; }
        
        public int? DisplayOrder { get; set; }
    }
}