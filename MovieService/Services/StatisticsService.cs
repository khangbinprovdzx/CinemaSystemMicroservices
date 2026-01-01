using MovieService.DTOs.Common;
using MovieService.DTOs.Movie;
using MovieService.DTOs.Review;
using MovieService.DTOs.Statistics;
using MovieService.Repositories.Interfaces;
using MovieService.Services.Interfaces;

namespace MovieService.Services
{
    public class StatisticsService : IStatisticsService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMovieRepository _movieRepository;
        private readonly IGenreRepository _genreRepository;
        private readonly IReviewRepository _reviewRepository;
        private readonly IPersonRepository _personRepository;
        private readonly IUserServiceClient _userServiceClient;
        private readonly ILogger<StatisticsService> _logger;

        public StatisticsService(
            IUnitOfWork unitOfWork,
            IMovieRepository movieRepository,
            IGenreRepository genreRepository,
            IReviewRepository reviewRepository,
            IPersonRepository personRepository,
            IUserServiceClient userServiceClient,
            ILogger<StatisticsService> logger)
        {
            _unitOfWork = unitOfWork;
            _movieRepository = movieRepository;
            _genreRepository = genreRepository;
            _reviewRepository = reviewRepository;
            _personRepository = personRepository;
            _userServiceClient = userServiceClient;
            _logger = logger;
        }

        /// <summary>
        /// 22. GET /api/staff/movies/statistics - Thống kê tổng quan về phim
        /// </summary>
        public async Task<ApiResponseDto<MovieStatisticsDto>> GetMovieStatisticsAsync()
        {
            try
            {
                // Lấy các thống kê cơ bản
                var totalMovies = await _movieRepository.CountMoviesAsync();
                var nowShowingCount = await _movieRepository.CountMoviesByStatusAsync("NowShowing");
                var comingSoonCount = await _movieRepository.CountMoviesByStatusAsync("ComingSoon");
                var endedCount = await _movieRepository.CountMoviesByStatusAsync("Ended");
                var totalReviews = await _reviewRepository.CountReviewsAsync();
                var totalViews = await _movieRepository.GetTotalViewsAsync();
                var averageRatingOverall = await _movieRepository.GetAverageRatingOverallAsync();

                // Lấy top rated movies (top 10)
                var topRatedMovies = await _movieRepository.GetTopRatedMoviesAsync(1, 10);
                var topRatedMovieDtos = topRatedMovies.Select(m => new MovieListDto
                {
                    MovieId = m.MovieId,
                    Title = m.Title,
                    PosterUrl = m.PosterUrl,
                    Duration = m.Duration,
                    Language = m.Language,
                    ReleaseDate = m.ReleaseDate,
                    Status = m.Status,
                    Rating = m.Rating,
                    AverageRating = m.AverageRating,
                    TotalReviews = m.TotalReviews,
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                // Lấy most viewed movies (top 10)
                var mostViewedMovies = await _movieRepository.GetTrendingMoviesAsync(1, 10);
                var mostViewedMovieDtos = mostViewedMovies.Select(m => new MovieListDto
                {
                    MovieId = m.MovieId,
                    Title = m.Title,
                    PosterUrl = m.PosterUrl,
                    Duration = m.Duration,
                    Language = m.Language,
                    ReleaseDate = m.ReleaseDate,
                    Status = m.Status,
                    Rating = m.Rating,
                    AverageRating = m.AverageRating,
                    TotalReviews = m.TotalReviews,
                    Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                }).ToList();

                // Lấy thống kê theo genre
                var genres = await _genreRepository.GetGenresWithMovieCountAsync();
                var topGenres = genres
                    .OrderByDescending(g => g.MovieGenres.Count)
                    .Take(10)
                    .Select(g => new GenreStatDto
                    {
                        GenreId = g.GenreId,
                        GenreName = g.Name,
                        MovieCount = g.MovieGenres.Count,
                        TotalViews = g.MovieGenres.Sum(mg => mg.Movie?.ViewCount ?? 0)
                    }).ToList();

                var statistics = new MovieStatisticsDto
                {
                    TotalMovies = totalMovies,
                    NowShowingCount = nowShowingCount,
                    ComingSoonCount = comingSoonCount,
                    EndedCount = endedCount,
                    TotalReviews = totalReviews,
                    AverageRatingOverall = averageRatingOverall,
                    TotalViews = (int)totalViews,
                    TopGenres = topGenres,
                    TopRatedMovies = topRatedMovieDtos,
                    MostViewedMovies = mostViewedMovieDtos
                };

                return new ApiResponseDto<MovieStatisticsDto>
                {
                    Success = true,
                    Message = "Lấy thống kê thành công",
                    Data = statistics
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movie statistics");
                return new ApiResponseDto<MovieStatisticsDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy thống kê",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 50. GET /api/admin/dashboard/statistics - Thống kê tổng quan cho dashboard
        /// </summary>
        public async Task<ApiResponseDto<DashboardDto>> GetDashboardStatisticsAsync()
        {
            try
            {
                // Lấy movie statistics
                var movieStatsResponse = await GetMovieStatisticsAsync();
                if (!movieStatsResponse.Success || movieStatsResponse.Data == null)
                {
                    return new ApiResponseDto<DashboardDto>
                    {
                        Success = false,
                        Message = "Không thể lấy thống kê phim"
                    };
                }

                // Đếm tổng số persons (cần thêm method này vào IPersonRepository)
                var totalPersons = await _personRepository.CountAsync();

                // Đếm tổng số genres
                var totalGenres = await _genreRepository.CountGenresAsync();

                // Đếm reviews theo thời gian
                var now = DateTime.UtcNow;
                var today = now.Date;
                var weekStart = today.AddDays(-(int)today.DayOfWeek);
                var monthStart = new DateTime(now.Year, now.Month, 1);

                var allReviews = await _reviewRepository.GetAllAsync();
                var reviewsToday = allReviews.Count(r => r.CreatedAt.Date == today);
                var reviewsThisWeek = allReviews.Count(r => r.CreatedAt >= weekStart);
                var reviewsThisMonth = allReviews.Count(r => r.CreatedAt >= monthStart);

                var dashboard = new DashboardDto
                {
                    MovieStats = movieStatsResponse.Data,
                    TotalPersons = totalPersons,
                    TotalGenres = totalGenres,
                    ReviewsToday = reviewsToday,
                    ReviewsThisWeek = reviewsThisWeek,
                    ReviewsThisMonth = reviewsThisMonth
                };

                return new ApiResponseDto<DashboardDto>
                {
                    Success = true,
                    Message = "Lấy thống kê dashboard thành công",
                    Data = dashboard
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard statistics");
                return new ApiResponseDto<DashboardDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy thống kê dashboard",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 51. GET /api/admin/reports/movies - Báo cáo chi tiết về phim
        /// </summary>
        public async Task<ApiResponseDto<MovieStatisticsDto>> GetMovieReportAsync(DateTime from, DateTime to)
        {
            try
            {
                // Kiểm tra khoảng thời gian hợp lệ
                if (from > to)
                {
                    return new ApiResponseDto<MovieStatisticsDto>
                    {
                        Success = false,
                        Message = "Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc"
                    };
                }

                // Lấy phim được tạo trong khoảng thời gian
                var (movies, totalCount) = await _movieRepository.GetMoviesAsync(
                    search: null,
                    status: null,
                    genreIds: null,
                    language: null,
                    country: null,
                    rating: null,
                    yearFrom: from.Year,
                    yearTo: to.Year,
                    minRating: null,
                    sortBy: "ReleaseDate",
                    sortOrder: "desc",
                    pageNumber: 1,
                    pageSize: int.MaxValue
                );

                var filteredMovies = movies.Where(m => m.CreatedAt >= from && m.CreatedAt <= to).ToList();

                // Thống kê
                var totalMovies = filteredMovies.Count;
                var nowShowingCount = filteredMovies.Count(m => m.Status == "NowShowing");
                var comingSoonCount = filteredMovies.Count(m => m.Status == "ComingSoon");
                var endedCount = filteredMovies.Count(m => m.Status == "Ended");
                var totalReviews = filteredMovies.Sum(m => m.TotalReviews);
                var totalViews = filteredMovies.Sum(m => m.ViewCount);
                var averageRating = filteredMovies.Any(m => m.TotalReviews > 0)
                    ? Math.Round(filteredMovies.Where(m => m.TotalReviews > 0).Average(m => m.AverageRating), 1)
                    : 0;

                // Top rated trong khoảng thời gian
                var topRatedMovieDtos = filteredMovies
                    .Where(m => m.TotalReviews > 0)
                    .OrderByDescending(m => m.AverageRating)
                    .ThenByDescending(m => m.TotalReviews)
                    .Take(10)
                    .Select(m => new MovieListDto
                    {
                        MovieId = m.MovieId,
                        Title = m.Title,
                        PosterUrl = m.PosterUrl,
                        Duration = m.Duration,
                        Language = m.Language,
                        ReleaseDate = m.ReleaseDate,
                        Status = m.Status,
                        Rating = m.Rating,
                        AverageRating = m.AverageRating,
                        TotalReviews = m.TotalReviews,
                        Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                    }).ToList();

                // Most viewed trong khoảng thời gian
                var mostViewedMovieDtos = filteredMovies
                    .OrderByDescending(m => m.ViewCount)
                    .Take(10)
                    .Select(m => new MovieListDto
                    {
                        MovieId = m.MovieId,
                        Title = m.Title,
                        PosterUrl = m.PosterUrl,
                        Duration = m.Duration,
                        Language = m.Language,
                        ReleaseDate = m.ReleaseDate,
                        Status = m.Status,
                        Rating = m.Rating,
                        AverageRating = m.AverageRating,
                        TotalReviews = m.TotalReviews,
                        Genres = m.MovieGenres.Select(mg => mg.Genre.Name).ToList()
                    }).ToList();

                var report = new MovieStatisticsDto
                {
                    TotalMovies = totalMovies,
                    NowShowingCount = nowShowingCount,
                    ComingSoonCount = comingSoonCount,
                    EndedCount = endedCount,
                    TotalReviews = totalReviews,
                    AverageRatingOverall = averageRating,
                    TotalViews = totalViews,
                    TopRatedMovies = topRatedMovieDtos,
                    MostViewedMovies = mostViewedMovieDtos,
                    TopGenres = new List<GenreStatDto>()
                };

                return new ApiResponseDto<MovieStatisticsDto>
                {
                    Success = true,
                    Message = $"Báo cáo phim từ {from:dd/MM/yyyy} đến {to:dd/MM/yyyy}",
                    Data = report
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting movie report from {From} to {To}", from, to);
                return new ApiResponseDto<MovieStatisticsDto>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy báo cáo phim",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        /// <summary>
        /// 52. GET /api/admin/reports/reviews - Báo cáo đánh giá
        /// </summary>
        public async Task<ApiResponseDto<List<ReviewDto>>> GetReviewReportAsync(DateTime from, DateTime to)
        {
            try
            {
                // Kiểm tra khoảng thời gian hợp lệ
                if (from > to)
                {
                    return new ApiResponseDto<List<ReviewDto>>
                    {
                        Success = false,
                        Message = "Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc"
                    };
                }

                // Lấy tất cả reviews trong khoảng thời gian
                var (reviews, _) = await _reviewRepository.GetReviewsAsync(
                    movieId: null,
                    userId: null,
                    minRating: null,
                    maxRating: null,
                    isVerified: null,
                    sortBy: "CreatedAt",
                    sortOrder: "desc",
                    pageNumber: 1,
                    pageSize: int.MaxValue
                );

                var filteredReviews = reviews
                    .Where(r => r.CreatedAt >= from && r.CreatedAt <= to)
                    .ToList();

                if (!filteredReviews.Any())
                {
                    return new ApiResponseDto<List<ReviewDto>>
                    {
                        Success = true,
                        Message = "Không có review nào trong khoảng thời gian này",
                        Data = new List<ReviewDto>()
                    };
                }

                // Lấy thông tin user
                var userIds = filteredReviews.Select(r => r.UserId).Distinct().ToList();
                var usersInfo = await _userServiceClient.GetUsersInfoAsync(userIds);

                var reviewDtos = filteredReviews.Select(r => new ReviewDto
                {
                    ReviewId = r.ReviewId,
                    MovieId = r.MovieId,
                    UserId = r.UserId,
                    UserName = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].FullName
                        : "Unknown User",
                    UserAvatar = usersInfo.ContainsKey(r.UserId)
                        ? usersInfo[r.UserId].Avatar
                        : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    IsVerified = r.IsVerified,
                    HelpfulCount = r.HelpfulCount
                }).ToList();

                return new ApiResponseDto<List<ReviewDto>>
                {
                    Success = true,
                    Message = $"Báo cáo review từ {from:dd/MM/yyyy} đến {to:dd/MM/yyyy} - Tổng: {reviewDtos.Count}",
                    Data = reviewDtos
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting review report from {From} to {To}", from, to);
                return new ApiResponseDto<List<ReviewDto>>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy báo cáo review",
                    Errors = new List<string> { ex.Message }
                };
            }
        }
    }
}