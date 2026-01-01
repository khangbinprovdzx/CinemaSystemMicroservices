namespace MovieService.DTOs.Person
{
    public class PersonMovieDto
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public DateTime ReleaseDate { get; set; }
        public string Role { get; set; } = string.Empty; // Director, Actor, Producer
        public string? CharacterName { get; set; }
    }
}