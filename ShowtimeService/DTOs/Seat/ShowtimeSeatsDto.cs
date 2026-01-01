using System.Collections.Generic;

namespace ShowtimeService.DTOs.Seat
{
    /// <summary>
    /// DTO sơ đồ ghế đầy đủ của suất chiếu
    /// </summary>
    public class ShowtimeSeatsDto
    {
        public int ShowtimeId { get; set; }
        public int RoomId { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public int ReservedSeats { get; set; }
        public int SoldSeats { get; set; }
        
        public decimal BasePrice { get; set; }
        public List<ShowtimeSeatDto> Seats { get; set; } = new();
        
        // Thông tin phụ
        public Dictionary<string, int> SeatTypeCounts { get; set; } = new(); // VD: {"Normal": 80, "VIP": 20}
        public Dictionary<string, decimal> SeatTypePrices { get; set; } = new(); // VD: {"Normal": 50000, "VIP": 70000}
    }
}