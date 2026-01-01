namespace MovieService.DTOs.Review
{
    public class ReviewFilterDto
    {
        public int? MovieId { get; set; }
        public int? UserId { get; set; }
        public int? MinRating { get; set; }
        public int? MaxRating { get; set; }
        public bool? IsVerified { get; set; }
        
        public string SortBy { get; set; } = "CreatedAt"; // CreatedAt, Rating, HelpfulCount
        public string SortOrder { get; set; } = "desc";
        
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}