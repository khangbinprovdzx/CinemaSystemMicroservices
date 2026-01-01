using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using BookingService.DTOs.External;
using BookingService.DTOs.Response;
using BookingService.Models;
using BookingService.Repositories.Interface;
using BookingService.Services.Interface;

namespace BookingService.Services
{
    /// <summary>
    /// Service quản lý chi tiết từng ghế trong booking
    /// </summary>
    public class BookingDetailService : IBookingDetailService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<BookingDetailService> _logger;

        public BookingDetailService(
            IUnitOfWork unitOfWork,
            ILogger<BookingDetailService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        #region CREATE

        /// <summary>
        /// Tạo booking details từ reserved seats data (từ ShowtimeService)
        /// Được gọi khi: Create booking (API #1)
        /// </summary>
        public async Task<List<BookingDetail>> CreateBookingDetailsAsync(
            int bookingId,
            decimal showtimeBasePrice,
            List<ReservedSeatDto> reservedSeats)
        {
            try
            {
                if (reservedSeats == null || !reservedSeats.Any())
                {
                    throw new ArgumentException("Reserved seats không được rỗng");
                }

                _logger.LogInformation(
                    "Tạo {Count} booking details cho Booking {BookingId}",
                    reservedSeats.Count, bookingId);

                var bookingDetails = new List<BookingDetail>();

                foreach (var seat in reservedSeats)
                {
                    // Validate seat data
                    if (string.IsNullOrWhiteSpace(seat.SeatLabel))
                    {
                        _logger.LogWarning("Seat {SeatId} không có label", seat.ShowtimeSeatId);
                        continue;
                    }

                    var bookingDetail = new BookingDetail
                    {
                        BookingId = bookingId,
                        ShowtimeSeatId = seat.ShowtimeSeatId,
                        
                        // Seat Info (snapshot từ ShowtimeService)
                        SeatRow = seat.SeatRow,
                        SeatNumber = seat.SeatNumber,
                        SeatLabel = seat.SeatLabel,
                        SeatType = seat.SeatType,

                        // Pricing
                        BasePrice = showtimeBasePrice, // Giá cơ bản từ showtime
                        ExtraPrice = seat.SeatExtraPrice, // Phụ thu từ seat type (VIP, Couple)
                        FinalPrice = seat.FinalPrice, // Tổng = Base + Extra (đã tính ở ShowtimeService)

                        CreatedAt = DateTime.UtcNow
                    };

                    bookingDetails.Add(bookingDetail);
                }

                // Bulk create
                await _unitOfWork.BookingDetails.BulkCreateAsync(bookingDetails);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Đã tạo {Count} booking details cho Booking {BookingId}, Total: {Total}đ",
                    bookingDetails.Count, bookingId, bookingDetails.Sum(bd => bd.FinalPrice));

                return bookingDetails;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi tạo booking details cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        #endregion

        #region QUERY

        /// <summary>
        /// Lấy booking details theo booking ID
        /// </summary>
        public async Task<List<BookingDetail>> GetByBookingIdAsync(int bookingId)
        {
            try
            {
                var details = await _unitOfWork.BookingDetails.GetByBookingIdAsync(bookingId);

                _logger.LogInformation(
                    "Lấy {Count} booking details cho Booking {BookingId}",
                    details.Count, bookingId);

                return details;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi lấy booking details cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        /// <summary>
        /// Lấy seat IDs theo booking ID (để gọi ShowtimeService)
        /// </summary>
        public async Task<List<int>> GetSeatIdsByBookingIdAsync(int bookingId)
        {
            try
            {
                var seatIds = await _unitOfWork.BookingDetails.GetSeatIdsByBookingIdAsync(bookingId);

                _logger.LogInformation(
                    "Lấy {Count} seat IDs cho Booking {BookingId}: [{Seats}]",
                    seatIds.Count, bookingId, string.Join(", ", seatIds));

                return seatIds;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi lấy seat IDs cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        #endregion

        #region CALCULATION

        /// <summary>
        /// Tính tổng giá từ booking details
        /// </summary>
        public async Task<decimal> CalculateTotalPriceAsync(int bookingId)
        {
            try
            {
                var totalPrice = await _unitOfWork.BookingDetails.GetTotalPriceByBookingIdAsync(bookingId);

                _logger.LogInformation(
                    "Total price của Booking {BookingId}: {Total}đ",
                    bookingId, totalPrice);

                return totalPrice;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi tính total price cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        /// <summary>
        /// Tính số lượng ghế
        /// </summary>
        public async Task<int> GetTotalSeatsAsync(int bookingId)
        {
            try
            {
                var count = await _unitOfWork.BookingDetails.CountByBookingIdAsync(bookingId);

                _logger.LogInformation(
                    "Total seats của Booking {BookingId}: {Count}",
                    bookingId, count);

                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi đếm seats cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        /// <summary>
        /// Calculate pricing breakdown (cho statistics)
        /// </summary>
        public async Task<PricingBreakdownDto> GetPricingBreakdownAsync(int bookingId)
        {
            try
            {
                var details = await GetByBookingIdAsync(bookingId);

                var breakdown = new PricingBreakdownDto
                {
                    TotalSeats = details.Count,
                    TotalBasePrice = details.Sum(d => d.BasePrice),
                    TotalExtraPrice = details.Sum(d => d.ExtraPrice),
                    TotalFinalPrice = details.Sum(d => d.FinalPrice),
                    
                    SeatTypeBreakdown = details
                        .GroupBy(d => d.SeatType)
                        .Select(g => new SeatTypeBreakdown
                        {
                            SeatType = g.Key,
                            Count = g.Count(),
                            TotalPrice = g.Sum(d => d.FinalPrice)
                        })
                        .ToList()
                };

                return breakdown;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi tính pricing breakdown cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        #endregion

        #region MAPPING

        /// <summary>
        /// Convert BookingDetail entities → BookingSeatDto list
        /// </summary>
        public List<BookingSeatDto> MapToBookingSeatDtos(List<BookingDetail> bookingDetails)
        {
            return bookingDetails.Select(MapToBookingSeatDto).ToList();
        }

        /// <summary>
        /// Convert single BookingDetail → BookingSeatDto
        /// </summary>
        public BookingSeatDto MapToBookingSeatDto(BookingDetail bookingDetail)
        {
            return new BookingSeatDto
            {
                BookingDetailId = bookingDetail.BookingDetailId,
                ShowtimeSeatId = bookingDetail.ShowtimeSeatId,
                SeatRow = bookingDetail.SeatRow,
                SeatNumber = bookingDetail.SeatNumber,
                SeatLabel = bookingDetail.SeatLabel,
                SeatType = bookingDetail.SeatType,
                BasePrice = bookingDetail.BasePrice,
                ExtraPrice = bookingDetail.ExtraPrice,
                FinalPrice = bookingDetail.FinalPrice
            };
        }

        #endregion

        #region DELETE

        /// <summary>
        /// Xóa tất cả booking details của một booking
        /// Được gọi khi: Delete booking (Admin)
        /// </summary>
        public async Task<bool> DeleteByBookingIdAsync(int bookingId)
        {
            try
            {
                _logger.LogInformation(
                    "Xóa booking details cho Booking {BookingId}",
                    bookingId);

                var result = await _unitOfWork.BookingDetails.DeleteByBookingIdAsync(bookingId);
                
                if (result)
                {
                    await _unitOfWork.SaveChangesAsync();
                    _logger.LogInformation(
                        "✅ Đã xóa booking details cho Booking {BookingId}",
                        bookingId);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Lỗi khi xóa booking details cho Booking {BookingId}", 
                    bookingId);
                throw;
            }
        }

        #endregion

        #region VALIDATION

        /// <summary>
        /// Validate seat data từ ShowtimeService
        /// </summary>
        public bool ValidateReservedSeatsData(List<ReservedSeatDto> reservedSeats)
        {
            if (reservedSeats == null || !reservedSeats.Any())
            {
                _logger.LogWarning("Reserved seats list is empty");
                return false;
            }

            foreach (var seat in reservedSeats)
            {
                // Check required fields
                if (seat.ShowtimeSeatId <= 0)
                {
                    _logger.LogWarning("Invalid ShowtimeSeatId: {Id}", seat.ShowtimeSeatId);
                    return false;
                }

                if (string.IsNullOrWhiteSpace(seat.SeatLabel))
                {
                    _logger.LogWarning("SeatLabel is empty for seat {Id}", seat.ShowtimeSeatId);
                    return false;
                }

                if (seat.FinalPrice <= 0)
                {
                    _logger.LogWarning("Invalid FinalPrice for seat {Label}: {Price}", 
                        seat.SeatLabel, seat.FinalPrice);
                    return false;
                }
            }

            return true;
        }

        #endregion
    }

    #region HELPER DTOs

    /// <summary>
    /// DTO pricing breakdown (cho statistics)
    /// </summary>
    public class PricingBreakdownDto
    {
        public int TotalSeats { get; set; }
        public decimal TotalBasePrice { get; set; }
        public decimal TotalExtraPrice { get; set; }
        public decimal TotalFinalPrice { get; set; }
        public List<SeatTypeBreakdown> SeatTypeBreakdown { get; set; } = new();
    }

    public class SeatTypeBreakdown
    {
        public string SeatType { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalPrice { get; set; }
    }

    #endregion
}