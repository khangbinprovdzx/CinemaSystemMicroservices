namespace BookingService.DTOs.Internal
{
    /// <summary>
    /// DTO kết quả expire pending bookings (background job)
    /// </summary>
    public class ExpireBookingsResultDto
    {
        public int TotalExpired { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public System.DateTime ExecutedAt { get; set; }
        public double ExecutionTimeSeconds { get; set; }
    }
}