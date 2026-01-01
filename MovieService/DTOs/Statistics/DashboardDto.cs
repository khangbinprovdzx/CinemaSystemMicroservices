namespace MovieService.DTOs.Statistics
{
    public class DashboardDto
    {
        public MovieStatisticsDto MovieStats { get; set; } = new MovieStatisticsDto();
        public int TotalPersons { get; set; }
        public int TotalGenres { get; set; }
        public int ReviewsToday { get; set; }
        public int ReviewsThisWeek { get; set; }
        public int ReviewsThisMonth { get; set; }
    }
}