using System.Collections.Generic;
using TheaterService.DTOs.Room;

namespace TheaterService.DTOs.Cinema
{
    /// <summary>
    /// DTO trả về Cinema kèm danh sách Rooms (cho Internal API)
    /// </summary>
    public class CinemaWithRoomsDto
    {
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; }
        public List<RoomDto> Rooms { get; set; } = new();
    }
}