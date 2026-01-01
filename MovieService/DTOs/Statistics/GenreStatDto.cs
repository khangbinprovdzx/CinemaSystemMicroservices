namespace MovieService.DTOs.Statistics
{
    public class GenreStatDto
    {
        public int GenreId { get; set; }
        public string GenreName { get; set; } = string.Empty;
        public int MovieCount { get; set; }
        public int TotalViews { get; set; }
    }
}