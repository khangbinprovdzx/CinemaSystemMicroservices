namespace MovieService.DTOs.Movie
{
    public class MovieFilterDto
    {
        public string? Search { get; set; } // Search by title
        public string? Status { get; set; } // ComingSoon, NowShowing, Ended
        public List<int>? GenreIds { get; set; }
        public string? Language { get; set; }
        public string? Country { get; set; }
        public string? Rating { get; set; }
        public int? YearFrom { get; set; }
        public int? YearTo { get; set; }
        public double? MinRating { get; set; }
        
        // Sorting
        public string SortBy { get; set; } = "ReleaseDate"; // ReleaseDate, Title, AverageRating, ViewCount
        public string SortOrder { get; set; } = "desc"; // asc, desc
        
        // Pagination
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}