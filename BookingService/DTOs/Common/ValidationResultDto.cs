using System.Collections.Generic;

namespace BookingService.DTOs.Common
{
    /// <summary>
    /// DTO kết quả validation
    /// </summary>
    public class ValidationResultDto
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();

        public static ValidationResultDto Success()
        {
            return new ValidationResultDto { IsValid = true };
        }

        public static ValidationResultDto Failure(params string[] errors)
        {
            return new ValidationResultDto
            {
                IsValid = false,
                Errors = new List<string>(errors)
            };
        }
    }
}