using System.ComponentModel.DataAnnotations;

namespace MovieService.Models
{
    public class MoviePerson
    {
        public int MovieId { get; set; }
        public Movie Movie { get; set; } = null!;

        public int PersonId { get; set; }
        public Person Person { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string Role { get; set; } = "Actor"; // Director, Actor, Producer, Writer
        
        [MaxLength(200)]
        public string? CharacterName { get; set; } // nếu là diễn viên
        
        public int DisplayOrder { get; set; } = 0; // thứ tự hiển thị
    }
}