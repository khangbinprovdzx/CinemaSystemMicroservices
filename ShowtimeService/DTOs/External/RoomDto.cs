namespace ShowtimeService.DTOs.External
{
    /// <summary>
    /// DTO đầy đủ thông tin Room từ TheaterService
    /// </summary>
    public class RoomDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public int RowCount { get; set; }
        public int SeatsPerRow { get; set; }
        public int TotalSeats { get; set; }
        public bool IsActive { get; set; }
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
    }
}