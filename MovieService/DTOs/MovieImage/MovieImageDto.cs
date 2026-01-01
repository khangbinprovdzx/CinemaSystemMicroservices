namespace MovieService.DTOs.MovieImage
{
    public class MovieImageDto
    {
        public int ImageId { get; set; }
        public int MovieId { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string ImageType { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
    }
}