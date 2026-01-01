using System.ComponentModel.DataAnnotations;

namespace MovieService.DTOs.Review
{
    /// <summary>
    /// DTO để xác minh review
    /// </summary>
    public class VerifyReviewDto
    {
        [Required]
        public bool IsVerified { get; set; }
    }
}