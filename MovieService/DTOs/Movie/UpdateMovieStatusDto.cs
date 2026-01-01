using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.Movie
{
    public class UpdateMovieStatusDto
    {
        [Required]
        [RegularExpression("^(ComingSoon|NowShowing|Ended)$", ErrorMessage = "Status must be ComingSoon, NowShowing, or Ended")]
        public string Status { get; set; } = string.Empty;
    }
}