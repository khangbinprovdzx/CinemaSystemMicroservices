using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.MovieGenre
{
    public class AddMovieGenreDto
    {
        [Required]
        public List<int> GenreIds { get; set; } = new List<int>();
    }
}