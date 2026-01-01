using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using ShowtimeService.DTOs.Seat;
using ShowtimeService.Models;
using ShowtimeService.Repositories.Interface;
using ShowtimeService.Services.Interface;

namespace ShowtimeService.Services
{
    /// <summary>
    /// Service quản lý ghế trong suất chiếu
    /// </summary>
    public class ShowtimeSeatService : IShowtimeSeatService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITheaterApiClient _theaterClient;
        private readonly ILogger<ShowtimeSeatService> _logger;

        public ShowtimeSeatService(
            IUnitOfWork unitOfWork,
            ITheaterApiClient theaterClient,
            ILogger<ShowtimeSeatService> logger)
        {
            _unitOfWork = unitOfWork;
            _theaterClient = theaterClient;
            _logger = logger;
        }

        /// <summary>
        /// 1. Tạo ghế tự động cho showtime mới (copy từ TheaterService)
        /// Copy ghế từ Room template → Tạo ShowtimeSeat độc lập
        /// Ghế gốc thay đổi không ảnh hưởng ShowtimeSeat đã tạo
        /// </summary>
        public async Task<bool> GenerateSeatsForShowtimeAsync(int showtimeId, int roomId, decimal basePrice)
        {
            try
            {
                _logger.LogInformation("🪑 Generating seats for Showtime {ShowtimeId} from Room {RoomId}", showtimeId, roomId);

                // Lấy layout ghế từ TheaterService
                var seatLayout = await _theaterClient.GetRoomLayoutAsync(roomId);
                if (seatLayout == null || !seatLayout.Seats.Any())
                {
                    _logger.LogWarning("⚠️ Room {RoomId} has no seats or layout not found", roomId);
                    return false;
                }

                // Map SeatTemplate → ShowtimeSeat
                var showtimeSeats = seatLayout.Seats
                    .Where(s => s.IsActive) // Chỉ copy ghế active
                    .Select(seat => new ShowtimeSeat
                    {
                        ShowtimeId = showtimeId,
                        SeatTemplateId = seat.SeatTemplateId,
                        SeatRow = seat.SeatRow,
                        SeatNumber = seat.SeatNumber,
                        SeatLabel = seat.SeatLabel,
                        SeatType = seat.SeatTypeName,
                        SeatExtraPrice = seat.ExtraPrice,
                        FinalPrice = basePrice + seat.ExtraPrice,
                        Status = "Available",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    })
                    .ToList();

                if (!showtimeSeats.Any())
                {
                    _logger.LogWarning("⚠️ No active seats found in Room {RoomId}", roomId);
                    return false;
                }

                // Bulk insert ghế
                await _unitOfWork.ShowtimeSeats.BulkCreateAsync(showtimeSeats);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Successfully generated {Count} seats for Showtime {ShowtimeId}", 
                    showtimeSeats.Count, showtimeId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error generating seats for Showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        /// <summary>
        /// 2. Lấy danh sách ghế của showtime
        /// </summary>
        public async Task<List<ShowtimeSeatDto>> GetSeatsByShowtimeAsync(
            int showtimeId, 
            string? userId = null) // ← Thêm userId parameter
        {
            try
            {
                _logger.LogInformation("📋 Getting seats for Showtime {ShowtimeId}", showtimeId);

                var seats = await _unitOfWork.ShowtimeSeats.GetByShowtimeIdAsync(showtimeId);

                var seatDtos = seats.Select(s => new ShowtimeSeatDto
                {
                    ShowtimeSeatId = s.ShowtimeSeatId,
                    ShowtimeId = s.ShowtimeId,
                    SeatTemplateId = s.SeatTemplateId,
                    SeatRow = s.SeatRow,
                    SeatNumber = s.SeatNumber,
                    SeatLabel = s.SeatLabel,
                    SeatType = s.SeatType,
                    SeatExtraPrice = s.SeatExtraPrice,
                    FinalPrice = s.FinalPrice,
                    Status = s.Status,
                    ReservedAt = s.ReservedAt,
                    ReservedUntil = s.ReservedUntil,
                    // ✅ FIX: Check userId
                    IsReservedByMe = !string.IsNullOrEmpty(userId) && 
                                    s.Status == "Reserved" && 
                                    s.ReservedByUserId == userId
                }).ToList();

                return seatDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting seats");
                throw;
            }
        }

        /// <summary>
        /// 3. Reserve ghế (giữ tạm 5-15 phút)
        /// Check ghế available
        /// Set status = Reserved với timeout
        /// Transaction-safe
        /// </summary>
        public async Task<bool> ReserveSeatsAsync(
            int showtimeId, 
            List<int> seatIds, 
            string userId, 
            int reservationMinutes)
        {
            try
            {
                _logger.LogInformation(
                    "🔒 Reserving {Count} seats for User {UserId} in Showtime {ShowtimeId} ({Minutes}min)", 
                    seatIds.Count, userId, showtimeId, reservationMinutes);

                await _unitOfWork.BeginTransactionAsync();

                // Lấy ghế và lock (FOR UPDATE)
                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(seatIds);

                // Validate: Tất cả ghế phải thuộc showtime này
                if (seats.Any(s => s.ShowtimeId != showtimeId))
                {
                    _logger.LogWarning("⚠️ Some seats do not belong to Showtime {ShowtimeId}", showtimeId);
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                // Validate: Tất cả ghế phải Available
                var unavailableSeats = seats.Where(s => s.Status != "Available").ToList();
                if (unavailableSeats.Any())
                {
                    _logger.LogWarning(
                        "⚠️ Seats are not available: {Seats}", 
                        string.Join(", ", unavailableSeats.Select(s => s.SeatLabel)));
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                // Reserve ghế
                var reservedAt = DateTime.UtcNow;
                var reservedUntil = reservedAt.AddMinutes(reservationMinutes);

                foreach (var seat in seats)
                {
                    seat.Status = "Reserved";
                    seat.ReservedAt = reservedAt;
                    seat.ReservedUntil = reservedUntil;
                    seat.ReservedByUserId = userId;
                    seat.UpdatedAt = DateTime.UtcNow;
                }

                await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seats);

                // Cập nhật số ghế reserved của Showtime
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime != null)
                {
                    showtime.ReservedSeats += seatIds.Count;
                    showtime.AvailableSeats -= seatIds.Count;
                    await _unitOfWork.Showtimes.UpdateAsync(showtime);
                }

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ Successfully reserved {Count} seats until {Until}", 
                    seatIds.Count, reservedUntil);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error reserving seats for Showtime {ShowtimeId}", showtimeId);
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// 4. Release ghế (hủy reservation)
        /// ✅ Chỉ user giữ ghế mới được release
        /// ✅ Transaction-safe
        /// </summary>
        public async Task<bool> ReleaseSeatsAsync(int showtimeId, List<int> seatIds, string userId)
        {
            try
            {
                _logger.LogInformation(
                    "🔓 Releasing {Count} seats by User {UserId} in Showtime {ShowtimeId}", 
                    seatIds.Count, userId, showtimeId);

                await _unitOfWork.BeginTransactionAsync();

                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(seatIds);

                // Validate: Ghế phải Reserved và thuộc user này
                var invalidSeats = seats.Where(s => 
                    s.ShowtimeId != showtimeId || 
                    s.Status != "Reserved" || 
                    s.ReservedByUserId != userId).ToList();

                if (invalidSeats.Any())
                {
                    _logger.LogWarning(
                        "⚠️ Cannot release seats: {Seats} (not reserved by this user)", 
                        string.Join(", ", invalidSeats.Select(s => s.SeatLabel)));
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                // Release ghế
                foreach (var seat in seats)
                {
                    seat.Status = "Available";
                    seat.ReservedAt = null;
                    seat.ReservedUntil = null;
                    seat.ReservedByUserId = null;
                    seat.UpdatedAt = DateTime.UtcNow;
                }

                await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seats);

                // Cập nhật số ghế của Showtime
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime != null)
                {
                    showtime.ReservedSeats -= seatIds.Count;
                    showtime.AvailableSeats += seatIds.Count;
                    await _unitOfWork.Showtimes.UpdateAsync(showtime);
                }

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation("✅ Successfully released {Count} seats", seatIds.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error releasing seats for Showtime {ShowtimeId}", showtimeId);
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// 5. Confirm booking (Reserved → Sold)
        /// ✅ Gọi từ BookingService sau khi thanh toán thành công
        /// </summary>
        public async Task<bool> ConfirmSeatsAsync(int showtimeId, List<int> seatIds, int bookingId)
        {
            try
            {
                _logger.LogInformation(
                    "💰 Confirming {Count} seats for Booking {BookingId} in Showtime {ShowtimeId}", 
                    seatIds.Count, bookingId, showtimeId);

                await _unitOfWork.BeginTransactionAsync();

                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(seatIds);

                // Validate: Ghế phải Reserved
                var invalidSeats = seats.Where(s => 
                    s.ShowtimeId != showtimeId || 
                    s.Status != "Reserved").ToList();

                if (invalidSeats.Any())
                {
                    _logger.LogWarning(
                        "⚠️ Cannot confirm seats: {Seats} (not reserved)", 
                        string.Join(", ", invalidSeats.Select(s => s.SeatLabel)));
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                // Chuyển sang Sold
                var soldAt = DateTime.UtcNow;
                foreach (var seat in seats)
                {
                    seat.Status = "Sold";
                    seat.BookingId = bookingId;
                    seat.SoldAt = soldAt;
                    seat.UpdatedAt = soldAt;
                    // Giữ lại ReservedByUserId để biết ai đã mua
                }

                await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seats);

                // Cập nhật số ghế của Showtime
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime != null)
                {
                    showtime.ReservedSeats -= seatIds.Count;
                    showtime.SoldSeats += seatIds.Count;
                    await _unitOfWork.Showtimes.UpdateAsync(showtime);
                }

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ Successfully confirmed {Count} seats for Booking {BookingId}", 
                    seatIds.Count, bookingId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error confirming seats for Showtime {ShowtimeId}", showtimeId);
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// 6. Cancel booking (Sold → Available)
        /// ✅ Gọi khi BookingService hủy booking (refund)
        /// </summary>
        public async Task<bool> CancelSeatsAsync(int showtimeId, List<int> seatIds)
        {
            try
            {
                _logger.LogInformation(
                    "🔙 Canceling {Count} seats in Showtime {ShowtimeId}", 
                    seatIds.Count, showtimeId);

                await _unitOfWork.BeginTransactionAsync();

                var seats = await _unitOfWork.ShowtimeSeats.GetByIdsAsync(seatIds);

                // Validate: Ghế phải Sold
                var invalidSeats = seats.Where(s => 
                    s.ShowtimeId != showtimeId || 
                    s.Status != "Sold").ToList();

                if (invalidSeats.Any())
                {
                    _logger.LogWarning(
                        "⚠️ Cannot cancel seats: {Seats} (not sold)", 
                        string.Join(", ", invalidSeats.Select(s => s.SeatLabel)));
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                // Chuyển về Available
                foreach (var seat in seats)
                {
                    seat.Status = "Available";
                    seat.BookingId = null;
                    seat.SoldAt = null;
                    seat.ReservedAt = null;
                    seat.ReservedUntil = null;
                    seat.ReservedByUserId = null;
                    seat.UpdatedAt = DateTime.UtcNow;
                }

                await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seats);

                // Cập nhật số ghế của Showtime
                var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                if (showtime != null)
                {
                    showtime.SoldSeats -= seatIds.Count;
                    showtime.AvailableSeats += seatIds.Count;
                    await _unitOfWork.Showtimes.UpdateAsync(showtime);
                }

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation("✅ Successfully canceled {Count} seats", seatIds.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error canceling seats for Showtime {ShowtimeId}", showtimeId);
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        /// <summary>
        /// 7. Kiểm tra ghế có available không
        /// </summary>
        public async Task<bool> AreSeatsAvailableAsync(int showtimeId, List<int> seatIds)
        {
            try
            {
                return await _unitOfWork.ShowtimeSeats.AreSeatsAvailableAsync(showtimeId, seatIds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error checking seat availability for Showtime {ShowtimeId}", showtimeId);
                throw;
            }
        }

        /// <summary>
        /// 8. Release expired reservations (Background Job)
        /// ✅ Tự động hủy các reservation quá hạn
        /// ✅ Chạy mỗi 1-5 phút bởi Background Service
        /// </summary>
        public async Task<int> ReleaseExpiredReservationsAsync()
        {
            try
            {
                _logger.LogInformation("⏰ Checking for expired reservations...");

                var expiredSeats = await _unitOfWork.ShowtimeSeats.GetExpiredReservationsAsync();

                if (!expiredSeats.Any())
                {
                    _logger.LogInformation("✅ No expired reservations found");
                    return 0;
                }

                await _unitOfWork.BeginTransactionAsync();

                // Group by ShowtimeId để cập nhật count hiệu quả
                var showtimeGroups = expiredSeats.GroupBy(s => s.ShowtimeId);

                foreach (var group in showtimeGroups)
                {
                    var showtimeId = group.Key;
                    var seats = group.ToList();

                    // Release ghế
                    foreach (var seat in seats)
                    {
                        seat.Status = "Available";
                        seat.ReservedAt = null;
                        seat.ReservedUntil = null;
                        seat.ReservedByUserId = null;
                        seat.UpdatedAt = DateTime.UtcNow;
                    }

                    await _unitOfWork.ShowtimeSeats.BulkUpdateAsync(seats);

                    // Cập nhật Showtime count
                    var showtime = await _unitOfWork.Showtimes.GetByIdAsync(showtimeId);
                    if (showtime != null)
                    {
                        showtime.ReservedSeats -= seats.Count;
                        showtime.AvailableSeats += seats.Count;
                        await _unitOfWork.Showtimes.UpdateAsync(showtime);
                    }

                    _logger.LogInformation(
                        "🔓 Released {Count} expired seats in Showtime {ShowtimeId}", 
                        seats.Count, showtimeId);
                }

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation("✅ Successfully released {Total} expired reservations", expiredSeats.Count);

                return expiredSeats.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error releasing expired reservations");
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }
    }
}