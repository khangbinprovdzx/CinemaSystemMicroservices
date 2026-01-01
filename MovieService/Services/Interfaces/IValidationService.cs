using System.Threading.Tasks;
using MovieService.DTOs.Common;

namespace MovieService.Services.Interfaces
{
    /// <summary>
    /// Service để validate business rules
    /// </summary>
    public interface IValidationService
    {
        Task<ValidationResultDto> ValidateMovieExistsAsync(int movieId);
        Task<ValidationResultDto> ValidateGenreExistsAsync(int genreId);
        Task<ValidationResultDto> ValidatePersonExistsAsync(int personId);
        Task<ValidationResultDto> ValidateReviewExistsAsync(int reviewId);
        Task<ValidationResultDto> ValidateUserOwnsReviewAsync(int reviewId, int userId);
        Task<ValidationResultDto> ValidateUserHasNotReviewedMovieAsync(int userId, int movieId);
        Task<ValidationResultDto> ValidateGenreNotExistsByNameAsync(string genreName);
        Task<ValidationResultDto> ValidateMovieNotDeletedAsync(int movieId);
    }

    public class ValidationResultDto
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        
        public static ValidationResultDto Success() => new ValidationResultDto { IsValid = true };
        public static ValidationResultDto Fail(string message) => new ValidationResultDto { IsValid = false, ErrorMessage = message };
    }
}