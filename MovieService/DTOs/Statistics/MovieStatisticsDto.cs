using MovieService.DTOs.Movie;

namespace MovieService.DTOs.Statistics
{
    public class MovieStatisticsDto
    {
        public int TotalMovies { get; set; }
        public int NowShowingCount { get; set; }
        public int ComingSoonCount { get; set; }
        public int EndedCount { get; set; }
        public int TotalReviews { get; set; }
        public double AverageRatingOverall { get; set; }
        public int TotalViews { get; set; }
        
        public List<GenreStatDto> TopGenres { get; set; } = new List<GenreStatDto>();
        public List<MovieListDto> TopRatedMovies { get; set; } = new List<MovieListDto>();
        public List<MovieListDto> MostViewedMovies { get; set; } = new List<MovieListDto>();
    }
}