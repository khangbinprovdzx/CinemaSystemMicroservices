namespace MovieService.DTOs.Genre
{
    public class GenreDto
    {
        public int GenreId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int MovieCount { get; set; } // Số lượng phim
    }
}