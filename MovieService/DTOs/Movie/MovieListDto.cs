namespace MovieService.DTOs.Movie
{
    public class MovieListDto
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public int Duration { get; set; }
        public string Language { get; set; } = string.Empty;
        public DateTime ReleaseDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Rating { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public List<string> Genres { get; set; } = new List<string>();
    }
}