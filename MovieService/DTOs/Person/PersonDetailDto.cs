namespace MovieService.DTOs.Person
{
    public class PersonDetailDto
    {
        public int PersonId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? PhotoUrl { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Nationality { get; set; }
        public int Age => DateOfBirth.HasValue 
            ? DateTime.UtcNow.Year - DateOfBirth.Value.Year 
            : 0;
        
        public List<PersonMovieDto> Movies { get; set; } = new List<PersonMovieDto>();
    }
}