namespace MovieService.DTOs.MoviePerson
{
    public class MoviePersonDto
    {
        public int PersonId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? CharacterName { get; set; }
        public int DisplayOrder { get; set; }
    }
}