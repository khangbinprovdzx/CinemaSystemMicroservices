using System.Collections.Generic;
using MovieService.Models;
using MovieService.DTOs.Movie;
using MovieService.DTOs.Genre;
using MovieService.DTOs.Person;
using MovieService.DTOs.Review;
using MovieService.DTOs.MovieImage;
using MovieService.DTOs.Favorite;
using MovieService.DTOs.MoviePerson;

namespace MovieService.Services.Interfaces
{
    /// <summary>
    /// Service để map giữa Entity và DTO (thay thế AutoMapper nếu cần)
    /// </summary>
    public interface IMapperService
    {
        // Movie mappings
        MovieListDto MapToMovieListDto(Movie movie);
        List<MovieListDto> MapToMovieListDto(IEnumerable<Movie> movies);
        MovieDetailDto MapToMovieDetailDto(Movie movie);
        Movie MapToMovie(CreateMovieDto createDto);
        void MapToMovie(UpdateMovieDto updateDto, Movie movie);

        // Genre mappings
        GenreDto MapToGenreDto(Genre genre);
        List<GenreDto> MapToGenreDto(IEnumerable<Genre> genres);
        Genre MapToGenre(CreateGenreDto createDto);
        void MapToGenre(UpdateGenreDto updateDto, Genre genre);

        // Person mappings
        PersonDto MapToPersonDto(Person person);
        List<PersonDto> MapToPersonDto(IEnumerable<Person> persons);
        PersonDetailDto MapToPersonDetailDto(Person person);
        PersonMovieDto MapToPersonMovieDto(MoviePerson moviePerson);
        Person MapToPerson(CreatePersonDto createDto);
        void MapToPerson(UpdatePersonDto updateDto, Person person);

        // Review mappings
        ReviewDto MapToReviewDto(Review review);
        List<ReviewDto> MapToReviewDto(IEnumerable<Review> reviews);
        Review MapToReview(CreateReviewDto createDto, int userId);
        void MapToReview(UpdateReviewDto updateDto, Review review);

        // MovieImage mappings
        MovieImageDto MapToMovieImageDto(MovieImage movieImage);
        List<MovieImageDto> MapToMovieImageDto(IEnumerable<MovieImage> movieImages);
        MovieImage MapToMovieImage(UploadImageDto uploadDto, int movieId);

        // Favorite mappings
        FavoriteDto MapToFavoriteDto(Favorite favorite);
        List<FavoriteDto> MapToFavoriteDto(IEnumerable<Favorite> favorites);

        // MoviePerson mappings
        MoviePersonDto MapToMoviePersonDto(MoviePerson moviePerson);
        List<MoviePersonDto> MapToMoviePersonDto(IEnumerable<MoviePerson> moviePersons);
        MoviePerson MapToMoviePerson(AddMoviePersonDto addDto, int movieId);
    }
}