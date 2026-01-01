namespace ShowtimeService.DTOs.External
{
    /// <summary>
    /// DTO thông tin phòng từ TheaterService
    /// </summary>
    public class RoomInfoDto
    {
        public int RoomId { get; set; }
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public int TotalSeats { get; set; }
        public string RoomType { get; set; } = string.Empty;
        public int RowCount { get; set; } // ✅ THÊM từ TheaterService.RoomDto
        public int SeatsPerRow { get; set; } // ✅ THÊM từ TheaterService.RoomDto
        public bool IsActive { get; set; }
    }
}