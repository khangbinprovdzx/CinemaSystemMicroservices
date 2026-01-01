namespace ShowtimeService.DTOs.External
{
    /// <summary>
    /// DTO thông tin phim từ MovieService
    /// </summary>
    public class MovieInfoDto
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public string? BackdropUrl { get; set; }
        public int Duration { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Rating { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<string> Genres { get; set; } = new();
    }
}