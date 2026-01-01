using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.Favorite
{
    public class AddFavoriteDto
    {
        [Required]
        public int MovieId { get; set; }
    }
}