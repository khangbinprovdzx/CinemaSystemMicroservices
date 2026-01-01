namespace MovieService.DTOs.Internal
{
    /// <summary>
    /// DTO đơn giản cho Internal API (ShowtimeService gọi)
    /// </summary>
    public class MovieInfoDto
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Duration { get; set; } // phút
        public string Status { get; set; } = string.Empty; // "NowShowing", "ComingSoon", "Ended"
        public string Rating { get; set; } = string.Empty; // "G", "PG", "PG-13", "R"
        public string? PosterUrl { get; set; }
        public string? BackdropUrl { get; set; }
        public string? Description { get; set; }
        public List<string> Genres { get; set; } = new();
    }

    /// <summary>
    /// DTO validate phim
    /// </summary>
    public class MovieValidationDto
    {
        public int MovieId { get; set; }
        public bool Exists { get; set; }
        public bool IsActive { get; set; } // Status = "NowShowing"
        public string Status { get; set; } = string.Empty;
        public string ValidationMessage { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO validate nhiều phim
    /// </summary>
    public class BatchValidateMoviesDto
    {
        public List<int> MovieIds { get; set; } = new();
    }
}