using System.Collections.Generic;

namespace TheaterService.DTOs.Internal
{
    /// <summary>
    /// DTO cho Internal API - Validate nhiều RoomIds
    /// </summary>
    public class RoomValidationRequestDto
    {
        public List<int> RoomIds { get; set; } = new();
    }

    public class RoomValidationResponseDto
    {
        public int RoomId { get; set; }
        public bool Exists { get; set; }
        public bool IsActive { get; set; }
        public int TotalSeats { get; set; }
    }
}
