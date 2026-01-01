using System.Threading.Tasks;
using ShowtimeService.DTOs.External;

namespace ShowtimeService.Services.Interface
{
    /// <summary>
    /// HTTP Client gọi MovieService
    /// </summary>
    public interface IMovieApiClient
    {
        /// <summary>
        /// Lấy thông tin phim từ MovieService
        /// </summary>
        Task<MovieInfoDto?> GetMovieInfoAsync(int movieId);

        /// <summary>
        /// Validate phim có tồn tại và active không
        /// </summary>
        Task<bool> ValidateMovieAsync(int movieId);
    }
}