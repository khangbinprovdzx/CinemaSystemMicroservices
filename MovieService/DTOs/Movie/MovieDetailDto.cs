using MovieService.DTOs.Genre;
using MovieService.DTOs.MovieImage;
using MovieService.DTOs.MoviePerson;
using MovieService.DTOs.Review;

namespace MovieService.DTOs.Movie
{
    public class MovieDetailDto
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Duration { get; set; }
        public string Language { get; set; } = string.Empty;
        public DateTime ReleaseDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public string? TrailerUrl { get; set; }
        public string Rating { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public int ViewCount { get; set; }
        
        public List<GenreDto> Genres { get; set; } = new List<GenreDto>();
        public List<MoviePersonDto> Cast { get; set; } = new List<MoviePersonDto>();
        public List<MoviePersonDto> Directors { get; set; } = new List<MoviePersonDto>();
        public List<MoviePersonDto> Producers { get; set; } = new List<MoviePersonDto>();
        public List<MovieImageDto> Images { get; set; } = new List<MovieImageDto>();
        public List<ReviewDto> TopReviews { get; set; } = new List<ReviewDto>();
    }
}