namespace MovieService.DTOs.Person
{
    public class PersonFilterDto
    {
        public string? Search { get; set; }
        public string? Nationality { get; set; }
        public string? Role { get; set; } // Filter by role in movies
        
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}