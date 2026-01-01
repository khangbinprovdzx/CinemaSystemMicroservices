namespace MovieService.DTOs.Person
{
    public class PersonDto
    {
        public int PersonId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Nationality { get; set; }
        public int Age => DateOfBirth.HasValue 
            ? DateTime.UtcNow.Year - DateOfBirth.Value.Year 
            : 0;
    }
}