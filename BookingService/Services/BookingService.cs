using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using BookingService.DTOs.Request;
using BookingService.DTOs.Response;
using BookingService.DTOs.Common;
using BookingService.DTOs.External;
using BookingService.DTOs.Internal;
using BookingService.Models;
using BookingService.Repositories.Interface;
using BookingService.Services.Interface;
using BookingService.Infrastructure.RabbitMQ;
using BookingService.Events.Messages;
using Microsoft.Extensions.Options;

namespace BookingService.Services
{
    /// <summary>
    /// Core Booking Service - Quản lý booking lifecycle
    /// ✅ FIXED: Không duplicate reserve seats
    /// </summary>
    public class BookingServiceImpl : IBookingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IShowtimeApiClient _showtimeClient;
        private readonly IBookingDetailService _bookingDetailService;
        private readonly IPaymentHistoryService _paymentHistoryService;
        private readonly ITicketService _ticketService;
        private readonly IMessagePublisher _messagePublisher; 
        private readonly RabbitMQConfiguration _rabbitConfig; 
        private readonly ILogger<BookingServiceImpl> _logger;

        public BookingServiceImpl(
            IUnitOfWork unitOfWork,
            IShowtimeApiClient showtimeClient,
            IBookingDetailService bookingDetailService,
            IPaymentHistoryService paymentHistoryService,
            ITicketService ticketService,
            IMessagePublisher messagePublisher, 
            IOptions<RabbitMQConfiguration> rabbitConfig, 
            ILogger<BookingServiceImpl> logger)
        {
            _unitOfWork = unitOfWork;
            _showtimeClient = showtimeClient;
            _bookingDetailService = bookingDetailService;
            _paymentHistoryService = paymentHistoryService;
            _ticketService = ticketService;
            _messagePublisher = messagePublisher; 
            _rabbitConfig = rabbitConfig.Value; 
            _logger = logger;
        }

        #region API #1: CREATE BOOKING (Reserve Seats)

        /// <summary>
        /// API #1: Tạo booking mới (REUSE reserved seats)
        /// ✅ FIXED FLOW:
        /// 1. Verify seats are reserved by user
        /// 2. Check reservation not expired
        /// 3. Reset timer to 10 minutes
        /// 4. Create booking record
        /// 5. Create booking details & payment history
        /// </summary>
        public async Task<BookingDetailResponseDto?> CreateBookingAsync(
            CreateBookingDto dto,
            string userId,
            string jwtToken)
        {
            try
            {
                _logger.LogInformation(
                    "🎬 Bắt đầu tạo booking: User {UserId}, Showtime {ShowtimeId}, {Count} ghế",
                    userId, dto.ShowtimeId, dto.ShowtimeSeatIds?.Count ?? 0);

                // ===== STEP 0: BASIC VALIDATION =====
                if (dto.ShowtimeSeatIds == null || !dto.ShowtimeSeatIds.Any())
                {
                    _logger.LogWarning("❌ Không có ghế nào được chọn");
                    return null;
                }

                if (dto.ShowtimeSeatIds.Count > 5)
                {
                    _logger.LogWarning("❌ Vượt quá số ghế cho phép: {Count}", dto.ShowtimeSeatIds.Count);
                    return null;
                }

                // ===== STEP 1: VALIDATE SHOWTIME (INTERNAL) =====
                _logger.LogInformation("🔍 Step 1: Validating showtime...");

                var showtimeValidation =
                    await _showtimeClient.ValidateShowtimeAsync(dto.ShowtimeId);

                if (!showtimeValidation.IsValid)
                {
                    _logger.LogWarning(
                        "❌ Showtime {ShowtimeId} không hợp lệ: {Error}",
                        dto.ShowtimeId,
                        showtimeValidation.ErrorMessage);
                    return null;
                }

                // Chặn showtime sắp bắt đầu (<10 phút)
                if (showtimeValidation.StartTime.HasValue)
                {
                    var minutesUntilStart =
                        (showtimeValidation.StartTime.Value - DateTime.UtcNow).TotalMinutes;

                    if (minutesUntilStart < 10)
                    {
                        _logger.LogWarning(
                            "❌ Showtime sắp bắt đầu ({Minutes} phút)",
                            minutesUntilStart);
                        return null;
                    }
                }

                // ===== STEP 2: GET USER RESERVED SEAT IDS (INTERNAL) =====
                _logger.LogInformation("🔍 Step 2: Getting user's reserved seats...");

                var reservedSeatIds =
                    await _showtimeClient.GetReservedSeatIdsByUserAsync(
                        dto.ShowtimeId,
                        userId);

                if (reservedSeatIds == null || !reservedSeatIds.Any())
                {
                    _logger.LogWarning(
                        "❌ User {UserId} has NO reserved seats in Showtime {ShowtimeId}",
                        userId, dto.ShowtimeId);
                    return null;
                }

                // ===== STEP 3: VERIFY SEAT MATCH =====
                _logger.LogInformation("🔍 Step 3: Verifying seat match...");

                var requestedSeatIds = dto.ShowtimeSeatIds.OrderBy(x => x).ToList();
                var actualReservedSeatIds = reservedSeatIds.OrderBy(x => x).ToList();

                if (!requestedSeatIds.SequenceEqual(actualReservedSeatIds))
                {
                    _logger.LogWarning(
                        "❌ SEAT MISMATCH!\nRequested: [{Requested}]\nReserved: [{Reserved}]",
                        string.Join(", ", requestedSeatIds),
                        string.Join(", ", actualReservedSeatIds));
                    return null;
                }

                _logger.LogInformation("✅ Seat match verified");

                // ===== STEP 4: RESET RESERVATION TIMER (PUBLIC – JWT) =====
                _logger.LogInformation("⏱️ Step 4: Resetting reservation timer to 10 minutes...");

                var resetTimerSuccess =
                    await _showtimeClient.ResetReservationTimerAsync(
                        dto.ShowtimeId,
                        requestedSeatIds,
                        10,
                        userId);

                if (!resetTimerSuccess)
                {
                    _logger.LogError("❌ Failed to reset reservation timer");
                    return null;
                }

                var expiresAt = DateTime.UtcNow.AddMinutes(10);

                // ===== STEP 5: BUILD RESERVED SEAT DTOs =====
                _logger.LogInformation("🔍 Step 5: Getting seat details from ShowtimeService...");

                var seatDetails = await _showtimeClient.GetSeatDetailsAsync(
                    dto.ShowtimeId,
                    requestedSeatIds);

                if (seatDetails == null || !seatDetails.Any())
                {
                    _logger.LogError("❌ Failed to get seat details from ShowtimeService");
                    return null;
                }

                var reservedSeats = seatDetails.Select(seat => new ReservedSeatDto
                {
                    ShowtimeSeatId = seat.ShowtimeSeatId,
                    SeatRow = seat.SeatRow,
                    SeatNumber = seat.SeatNumber,
                    SeatLabel = seat.SeatLabel,
                    SeatType = seat.SeatType,
                    SeatExtraPrice = seat.SeatExtraPrice,
                    FinalPrice = seat.FinalPrice,
                    Status = "Reserved"
                }).ToList();

                // ===== STEP 6: CALCULATE TOTAL PRICE =====
                var basePrice = showtimeValidation.BasePrice ?? 0;
                var totalPrice = basePrice * reservedSeats.Count;

                _logger.LogInformation(
                    "💰 Total price: {Total}₫ ({Count} seats)",
                    totalPrice,
                    reservedSeats.Count);

                // ===== STEP 7: CREATE BOOKING =====
                _logger.LogInformation("📝 Step 7: Creating booking record...");

                var booking = new Booking
                {
                    UserId = userId,
                    UserEmail = dto.UserEmail,
                    UserFullName = dto.UserFullName,
                    UserPhoneNumber = dto.UserPhoneNumber,

                    ShowtimeId = dto.ShowtimeId,
                    MovieId = showtimeValidation.MovieId ?? 0,
                    MovieTitle = showtimeValidation.MovieTitle ?? "Unknown",
                    CinemaId = showtimeValidation.CinemaId ?? 0,
                    CinemaName = showtimeValidation.CinemaName ?? "Unknown",
                    RoomId = showtimeValidation.RoomId ?? 0,
                    RoomName = showtimeValidation.RoomName ?? "Unknown",

                    ShowDate = showtimeValidation.StartTime ?? DateTime.UtcNow,

                    TotalSeats = reservedSeats.Count,
                    TotalPrice = totalPrice,

                    Status = "Pending",
                    PaymentStatus = "Pending",
                    PaymentMethod = "Cash",

                    BookingDate = DateTime.UtcNow,
                    ExpiresAt = expiresAt,

                    Notes = dto.Notes,

                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Bookings.CreateAsync(booking);
                await _unitOfWork.SaveChangesAsync();

                // ===== STEP 8: CREATE BOOKING DETAILS =====
                _logger.LogInformation("📝 Step 8: Creating booking details...");

                var bookingDetails =
                    await _bookingDetailService.CreateBookingDetailsAsync(
                        booking.BookingId,
                        basePrice,
                        reservedSeats);

                // ===== STEP 9: CREATE PAYMENT HISTORY =====
                _logger.LogInformation("💳 Step 9: Creating payment history...");

                await _paymentHistoryService.CreatePaymentHistoryAsync(
                    booking.BookingId,
                    "Pending",
                    booking.TotalPrice,
                    "Cash",
                    null,
                    "Booking created from reserved seats");

                _logger.LogInformation(
                    "✅ SUCCESS: Booking {BookingId} created, expires at {Expires}",
                    booking.BookingId,
                    booking.ExpiresAt.ToString("HH:mm:ss"));

                return MapToBookingDetailResponse(
                    booking,
                    bookingDetails,
                    new List<Ticket>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error creating booking");
                return null;
            }
        }



        #endregion

        #region API #2: GET BOOKING BY ID

        /// <summary>
        /// API #2: Lấy chi tiết booking theo ID
        /// ✅ UPDATED: Thêm logic Staff override (không check userId)
        /// </summary>
        public async Task<BookingDetailResponseDto?> GetBookingByIdAsync(
            int bookingId,
            string userId)
        {
            try
            {
                _logger.LogInformation(
                    "📋 Lấy booking {BookingId} cho User {UserId}",
                    bookingId, userId);

                var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} không tồn tại", bookingId);
                    return null;
                }

                // ✅ STAFF_OVERRIDE: Staff/Admin có thể xem bất kỳ booking nào
                bool isStaffOverride = userId == "STAFF_OVERRIDE";

                // Verify ownership (bỏ qua nếu là Staff)
                if (!isStaffOverride && booking.UserId != userId)
                {
                    _logger.LogWarning(
                        "❌ User {UserId} không có quyền xem Booking {BookingId}",
                        userId, bookingId);
                    return null;
                }

                var bookingDetails = booking.BookingDetails.ToList();
                var tickets = booking.Tickets.ToList();

                return MapToBookingDetailResponse(booking, bookingDetails, tickets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi lấy booking {BookingId}", bookingId);
                return null;
            }
        }

        #endregion

        #region API #3: GET MY BOOKINGS (History)

        /// <summary>
        /// API #3: Lấy danh sách bookings của user (history)
        /// </summary>
        public async Task<PaginatedResultDto<BookingSummaryDto>> GetMyBookingsAsync(
            string userId,
            BookingFilterDto filter)
        {
            try
            {
                _logger.LogInformation(
                    "📜 Lấy booking history cho User {UserId}, Page {Page}",
                    userId, filter.PageNumber);

                // Query với filter
                var (bookings, totalCount) = await _unitOfWork.Bookings.GetPagedAsync(
                    pageNumber: filter.PageNumber,
                    pageSize: filter.PageSize,
                    userId: userId,
                    showtimeId: filter.ShowtimeId,
                    cinemaId: filter.CinemaId,
                    status: filter.Status,
                    paymentStatus: filter.PaymentStatus,
                    fromDate: filter.FromDate,
                    toDate: filter.ToDate,
                    sortBy: filter.SortBy,
                    sortOrder: filter.SortOrder);

                var summaries = bookings.Select(b => MapToBookingSummary(b)).ToList();

                return new PaginatedResultDto<BookingSummaryDto>(
                    summaries,
                    totalCount,
                    filter.PageNumber,
                    filter.PageSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi lấy booking history");
                return new PaginatedResultDto<BookingSummaryDto>();
            }
        }

        #endregion

        #region API #4: CONFIRM PAYMENT

        /// <summary>
        /// API #4: Khởi tạo thanh toán (gửi request tới PaymentService qua RabbitMQ)
        /// ✅ REFACTORED: Không confirm trực tiếp, mà gửi PaymentRequestedEvent
        /// Flow:
        /// 1. Validate booking exists & Pending & not expired
        /// 2. Create PaymentHistory (Processing)
        /// 3. Publish PaymentRequestedEvent → PaymentService
        /// 4. Return booking info với status "Processing"
        /// 5. Đợi callback từ PaymentService (PaymentConfirmedEvent hoặc PaymentFailedEvent)
        /// </summary>
        public async Task<BookingDetailResponseDto?> InitiatePaymentAsync(
            int bookingId,
            ConfirmPaymentDto dto,
            string userId)
        {
            try
            {
                _logger.LogInformation(
                    "💳 Initiating payment for Booking {BookingId}, Method: {Method}",
                    bookingId, dto.PaymentMethod);

                // Step 1: Validate booking
                var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} not found", bookingId);
                    return null;
                }

                // Verify ownership
                if (booking.UserId != userId)
                {
                    _logger.LogWarning("❌ User does not have permission to pay for this booking");
                    return null;
                }

                // Check status
                if (booking.Status != "Pending")
                {
                    _logger.LogWarning(
                        "❌ Booking {BookingId} is not Pending: {Status}",
                        bookingId, booking.Status);
                    return null;
                }

                // Check not expired
                if (DateTime.UtcNow > booking.ExpiresAt)
                {
                    _logger.LogWarning(
                        "❌ Booking {BookingId} has expired: {ExpiresAt}",
                        bookingId, booking.ExpiresAt);

                    // Auto expire
                    booking.Status = "Expired";
                    await _unitOfWork.Bookings.UpdateAsync(booking);
                    await _unitOfWork.SaveChangesAsync();

                    return null;
                }

                // Step 2: Create Payment History (Processing)
                var correlationId = Guid.NewGuid().ToString();

                await _paymentHistoryService.CreatePaymentHistoryAsync(
                    bookingId,
                    "Processing",
                    booking.TotalPrice,
                    dto.PaymentMethod,
                    dto.PaymentTransactionId,
                    $"Payment initiated via RabbitMQ. CorrelationId: {correlationId}");

                await _unitOfWork.SaveChangesAsync();

                // Step 3: Get seat labels for receipt
                var bookingDetails = booking.BookingDetails.ToList();
                var seatLabels = bookingDetails
                    .OrderBy(bd => bd.SeatLabel)
                    .Select(bd => bd.SeatLabel)
                    .ToList();

                // Step 4: Build and publish PaymentRequestedEvent
                var paymentEvent = new PaymentRequestedEvent
                {
                    // Booking Info
                    BookingId = booking.BookingId,
                    UserId = booking.UserId,
                    UserEmail = booking.UserEmail,
                    UserFullName = booking.UserFullName,
                    UserPhoneNumber = booking.UserPhoneNumber,

                    // Payment Info
                    TotalAmount = booking.TotalPrice,
                    PaymentMethod = dto.PaymentMethod,
                    PaymentTransactionId = dto.PaymentTransactionId,

                    // Showtime Info (for receipt)
                    ShowtimeId = booking.ShowtimeId,
                    MovieTitle = booking.MovieTitle,
                    CinemaName = booking.CinemaName,
                    RoomName = booking.RoomName,
                    ShowDate = booking.ShowDate,
                    TotalSeats = booking.TotalSeats,
                    SeatLabels = seatLabels,

                    // Metadata
                    RequestedAt = DateTime.UtcNow,
                    ExpiresAt = booking.ExpiresAt,
                    CorrelationId = correlationId,
                    Notes = dto.PaymentResponse
                };

                await _messagePublisher.PublishAsync(
                    paymentEvent,
                    _rabbitConfig.PaymentRequestedRoutingKey,
                    correlationId);

                _logger.LogInformation(
                    "✅ Payment request published: BookingId={BookingId}, " +
                    "Method={Method}, CorrelationId={CorrelationId}",
                    bookingId, dto.PaymentMethod, correlationId);

                // Step 5: Return booking với status "Processing"
                // User sẽ polling hoặc nhận notification khi payment xong
                return MapToBookingDetailResponse(booking, bookingDetails, new List<Ticket>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error initiating payment for Booking {BookingId}", bookingId);
                return null;
            }
        }

        #endregion

        #region API #4: CONFIRM PAYMENT (DEPRECATED - Backward Compatibility)
        /// <summary>
        /// [DEPRECATED] API #4: Xác nhận thanh toán (old flow)
        /// ⚠️ Sử dụng InitiatePaymentAsync() thay thế
        /// </summary>
        [Obsolete("Use InitiatePaymentAsync() instead")]
        public async Task<BookingDetailResponseDto?> ConfirmPaymentAsync(int bookingId,ConfirmPaymentDto dto,string userId)
        {
            _logger.LogWarning(
            "⚠️ ConfirmPaymentAsync is deprecated. Redirecting to InitiatePaymentAsync...");
            // Redirect to new method
            return await InitiatePaymentAsync(bookingId, dto, userId);
        }

        #endregion


        #region API #5: CANCEL BOOKING

        /// <summary>
        /// API #5: Hủy booking
        /// Flow:
        /// 1. Validate booking & ownership
        /// 2. Check cancellation policy (>2 hours)
        /// 3. Calculate refund amount
        /// 4. Release/Cancel seats
        /// 5. Update Booking (Cancelled)
        /// 6. Create PaymentHistory (Refund)
        /// 7. Invalidate Tickets
        /// </summary>
        public async Task<bool> CancelBookingAsync(
            int bookingId,
            CancelBookingDto dto,
            string userId,
            string jwtToken) // ← THÊM JWT TOKEN
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "🚫 Hủy booking {BookingId}, Reason: {Reason}",
                    bookingId, dto.CancelReason);

                // Step 1: Validate booking
                var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} không tồn tại", bookingId);
                    return false;
                }

                // Verify ownership
                if (booking.UserId != userId)
                {
                    _logger.LogWarning("❌ User không có quyền cancel booking này");
                    return false;
                }

                // Check status (chỉ Pending hoặc Confirmed)
                if (booking.Status != "Pending" && booking.Status != "Confirmed")
                {
                    _logger.LogWarning(
                        "❌ Không thể cancel booking ở trạng thái {Status}",
                        booking.Status);
                    return false;
                }

                // Step 2: Check cancellation policy (>2 hours before showtime)
                var hoursBeforeShow = (booking.ShowDate - DateTime.UtcNow).TotalHours;

                if (hoursBeforeShow < 2)
                {
                    _logger.LogWarning(
                        "❌ Không thể hủy vé (<2 giờ trước suất chiếu): {Hours}h",
                        hoursBeforeShow);
                    return false;
                }

                // Step 3: Calculate refund amount
                decimal refundAmount = 0;
                if (booking.PaymentStatus == "Paid")
                {
                    refundAmount = _paymentHistoryService.CalculateRefundAmount(
                        booking.TotalPrice,
                        booking.ShowDate,
                        DateTime.UtcNow);
                }

                // Step 4: Release/Cancel seats in ShowtimeService
                var seatIds = await _bookingDetailService.GetSeatIdsByBookingIdAsync(bookingId);

                bool seatsReleased = false;
                if (booking.Status == "Pending")
                {
                    // Release reserved seats
                    var releaseRequest = new ReleaseSeatsRequestDto
                    {
                        SeatIds = seatIds
                    };

                    seatsReleased = await _showtimeClient.ReleaseSeatsAsync(
                        booking.ShowtimeId,
                        releaseRequest,
                        userId,
                        jwtToken); // ← PASS JWT TOKEN
                }
                else if (booking.Status == "Confirmed")
                {
                    // Cancel sold seats
                    var cancelRequest = new CancelBookingRequestDto
                    {
                        BookingId = bookingId,
                        SeatIds = seatIds
                    };

                    seatsReleased = await _showtimeClient.CancelBookingAsync(
                        booking.ShowtimeId,
                        cancelRequest);
                }

                if (!seatsReleased)
                {
                    _logger.LogWarning("⚠️ Release/Cancel seats thất bại, nhưng vẫn tiếp tục");
                }

                // Step 5: Update Booking
                booking.Status = "Cancelled";
                booking.CancelledAt = DateTime.UtcNow;
                booking.CancelReason = dto.CancelReason;
                booking.UpdatedAt = DateTime.UtcNow;

                if (refundAmount > 0)
                {
                    booking.PaymentStatus = "Refunded";
                }

                await _unitOfWork.Bookings.UpdateAsync(booking);

                // Step 6: Create PaymentHistory (Refund)
                if (refundAmount > 0)
                {
                    await _paymentHistoryService.RecordRefundAsync(
                        bookingId,
                        refundAmount,
                        dto.CancelReason);
                }

                // Step 7: Invalidate Tickets (nếu có)
                // ✅ FIX: Invalidate tickets bất kể status (vì có thể có tickets từ test data)
                await _ticketService.InvalidateTicketsAsync(bookingId);

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ Booking {BookingId} đã cancelled, Refund: {Refund}đ",
                    bookingId, refundAmount);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi cancel booking");
                await _unitOfWork.RollbackTransactionAsync();
                return false;
            }
        }

        #endregion

        #region MAPPING HELPERS

        /// <summary>
        /// Map Booking entity → BookingDetailResponseDto
        /// </summary>
        private BookingDetailResponseDto MapToBookingDetailResponse(
            Booking booking,
            List<BookingDetail> bookingDetails,
            List<Ticket> tickets)
        {
            var remainingSeconds = (int)(booking.ExpiresAt - DateTime.UtcNow).TotalSeconds;
            if (remainingSeconds < 0) remainingSeconds = 0;

            return new BookingDetailResponseDto
            {
                BookingId = booking.BookingId,

                UserId = booking.UserId,
                UserEmail = booking.UserEmail,
                UserFullName = booking.UserFullName,
                UserPhoneNumber = booking.UserPhoneNumber,

                ShowtimeId = booking.ShowtimeId,
                MovieId = booking.MovieId,
                MovieTitle = booking.MovieTitle,
                CinemaId = booking.CinemaId,
                CinemaName = booking.CinemaName,
                RoomId = booking.RoomId,
                RoomName = booking.RoomName,
                ShowDate = booking.ShowDate,

                TotalPrice = booking.TotalPrice,
                TotalSeats = booking.TotalSeats,
                Status = booking.Status,

                PaymentStatus = booking.PaymentStatus,
                PaymentMethod = booking.PaymentMethod,
                PaymentTransactionId = booking.PaymentTransactionId,

                BookingDate = booking.BookingDate,
                ExpiresAt = booking.ExpiresAt,
                RemainingSeconds = remainingSeconds,
                ConfirmedAt = booking.ConfirmedAt,
                CancelledAt = booking.CancelledAt,
                CancelReason = booking.CancelReason,

                Seats = _bookingDetailService.MapToBookingSeatDtos(bookingDetails),
                Tickets = tickets.Select(t => MapToTicketDto(t)).ToList(),

                Notes = booking.Notes
            };
        }

        /// <summary>
        /// Map Booking entity → BookingSummaryDto
        /// </summary>
        private BookingSummaryDto MapToBookingSummary(Booking booking)
        {
            var canCancel = booking.Status == "Pending" || booking.Status == "Confirmed";
            canCancel = canCancel && (booking.ShowDate - DateTime.UtcNow).TotalHours >= 2;

            var canViewTickets = booking.Status == "Confirmed";

            return new BookingSummaryDto
            {
                BookingId = booking.BookingId,
                MovieTitle = booking.MovieTitle,
                CinemaName = booking.CinemaName,
                RoomName = booking.RoomName,
                ShowDate = booking.ShowDate,
                TotalSeats = booking.TotalSeats,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                PaymentStatus = booking.PaymentStatus,
                BookingDate = booking.BookingDate,
                ConfirmedAt = booking.ConfirmedAt,
                CanCancel = canCancel,
                CanViewTickets = canViewTickets
            };
        }

        /// <summary>
        /// Map Ticket entity → TicketDto
        /// </summary>
        private TicketDto MapToTicketDto(Ticket ticket)
        {
            return new TicketDto
            {
                TicketId = ticket.TicketId,
                BookingId = ticket.BookingId,
                TicketCode = ticket.TicketCode,
                QRCode = ticket.QRCode,
                ShowtimeId = ticket.ShowtimeId,
                MovieTitle = ticket.MovieTitle,
                CinemaName = ticket.CinemaName,
                RoomName = ticket.RoomName,
                ShowDate = ticket.ShowDate,
                ShowTime = ticket.ShowTime,
                SeatLabel = ticket.SeatLabel,
                SeatType = ticket.SeatType,
                Price = ticket.Price,
                UserFullName = ticket.UserFullName,
                UserEmail = ticket.UserEmail,
                Status = ticket.Status,
                IssuedAt = ticket.IssuedAt,
                UsedAt = ticket.UsedAt
            };
        }

        #endregion


        #region API #8: GET ALL BOOKINGS (Staff/Admin)

        /// <summary>
        /// API #8: Lấy tất cả bookings với filters (Staff/Admin view)
        /// </summary>
        public async Task<PaginatedResultDto<BookingDto>> GetAllBookingsAsync(BookingFilterDto filter)
        {
            try
            {
                _logger.LogInformation(
                    "📊 Lấy all bookings - Page {Page}, Size {PageSize}",
                    filter.PageNumber, filter.PageSize);

                // Query với filter từ repository
                var (bookings, totalCount) = await _unitOfWork.Bookings.GetPagedAsync(
                    pageNumber: filter.PageNumber,
                    pageSize: filter.PageSize,
                    userId: filter.UserId,
                    showtimeId: filter.ShowtimeId,
                    cinemaId: filter.CinemaId,
                    status: filter.Status,
                    paymentStatus: filter.PaymentStatus,
                    fromDate: filter.FromDate,
                    toDate: filter.ToDate,
                    sortBy: filter.SortBy,
                    sortOrder: filter.SortOrder);

                // Map to BookingDto
                var bookingDtos = bookings.Select(MapToBookingDto).ToList();

                _logger.LogInformation(
                    "✅ Đã lấy {Count}/{Total} bookings",
                    bookingDtos.Count, totalCount);

                return new PaginatedResultDto<BookingDto>(
                    bookingDtos,
                    totalCount,
                    filter.PageNumber,
                    filter.PageSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi lấy all bookings");
                throw;
            }
        }

        #endregion

        #region API #11: STAFF CANCEL BOOKING

        /// <summary>
        /// API #11: Hủy booking bởi Staff/Admin (không giới hạn thời gian)
        /// </summary>
        public async Task<bool> StaffCancelBookingAsync(int bookingId, CancelBookingDto dto)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "🚫 Staff cancel Booking {BookingId}, Reason: {Reason}",
                    bookingId, dto.CancelReason);

                // Step 1: Validate booking exists
                var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} không tồn tại", bookingId);
                    throw new KeyNotFoundException($"Booking {bookingId} không tồn tại");
                }

                // Check status (không thể cancel nếu đã cancelled/expired)
                if (booking.Status == "Cancelled" || booking.Status == "Expired")
                {
                    _logger.LogWarning(
                        "❌ Không thể cancel booking ở trạng thái {Status}",
                        booking.Status);
                    return false;
                }

                // Step 2: Calculate refund (nếu đã paid)
                decimal refundAmount = 0;
                if (booking.PaymentStatus == "Paid")
                {
                    // Staff cancel = 100% refund (không áp dụng policy như customer)
                    refundAmount = booking.TotalPrice;
                }

                // Step 3: Cancel seats in ShowtimeService
                var seatIds = await _bookingDetailService.GetSeatIdsByBookingIdAsync(bookingId);

                bool seatsReleased = false;
                if (booking.Status == "Pending")
                {
                    // Release reserved seats - cần JWT token (dùng internal API key thay thế)
                    var cancelRequest = new CancelBookingRequestDto
                    {
                        BookingId = bookingId,
                        SeatIds = seatIds
                    };

                    seatsReleased = await _showtimeClient.CancelBookingAsync(
                        booking.ShowtimeId,
                        cancelRequest);
                }
                else if (booking.Status == "Confirmed")
                {
                    // Cancel sold seats
                    var cancelRequest = new CancelBookingRequestDto
                    {
                        BookingId = bookingId,
                        SeatIds = seatIds
                    };

                    seatsReleased = await _showtimeClient.CancelBookingAsync(
                        booking.ShowtimeId,
                        cancelRequest);
                }

                if (!seatsReleased)
                {
                    _logger.LogWarning("⚠️ Release/Cancel seats thất bại, nhưng vẫn tiếp tục");
                }

                // Step 4: Update Booking
                booking.Status = "Cancelled";
                booking.CancelledAt = DateTime.UtcNow;
                booking.CancelReason = dto.CancelReason;
                booking.UpdatedAt = DateTime.UtcNow;

                if (refundAmount > 0)
                {
                    booking.PaymentStatus = "Refunded";
                }

                await _unitOfWork.Bookings.UpdateAsync(booking);

                // Step 5: Create PaymentHistory (Refund)
                if (refundAmount > 0)
                {
                    await _paymentHistoryService.RecordRefundAsync(
                        bookingId,
                        refundAmount,
                        dto.CancelReason);
                }

                // Step 6: Invalidate Tickets
                await _ticketService.InvalidateTicketsAsync(bookingId);

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ Staff cancelled Booking {BookingId}, Refund: {Refund}đ",
                    bookingId, refundAmount);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi staff cancel booking");
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        #endregion

        #region API #13: UPDATE BOOKING STATUS (Admin)

        /// <summary>
        /// API #13: Cập nhật trạng thái booking (Admin manual override)
        /// Cho phép Admin chuyển bất kỳ status nào (for troubleshooting)
        /// </summary>
        /// <summary>
        /// API #13: Cập nhật trạng thái booking (Admin manual override)
        /// ✅ FIXED: Properly handle PaymentStatus, PaymentMethod, and PaymentTransactionId
        /// </summary>
        public async Task<BookingDto?> UpdateBookingStatusAsync(
            int bookingId,
            UpdateBookingStatusDto dto)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "🔄 [ADMIN] Updating Booking {BookingId} status to {Status}, Reason: {Reason}",
                    bookingId, dto.Status, dto.Reason);

                // Step 1: Validate booking exists
                var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} không tồn tại", bookingId);
                    return null;
                }

                var oldStatus = booking.Status;
                var oldPaymentStatus = booking.PaymentStatus;
                var oldPaymentMethod = booking.PaymentMethod;

                // Step 2: Validate status transition
                var validStatuses = new[] { "Pending", "Confirmed", "Cancelled", "Expired" };
                if (!validStatuses.Contains(dto.Status))
                {
                    _logger.LogWarning(
                        "❌ Invalid status: {Status}. Must be one of: {ValidStatuses}",
                        dto.Status, string.Join(", ", validStatuses));
                    return null;
                }

                // Step 3: Determine PaymentStatus (auto or manual override)
                string newPaymentStatus;

                if (!string.IsNullOrWhiteSpace(dto.PaymentStatus))
                {
                    // Admin explicitly set PaymentStatus
                    newPaymentStatus = dto.PaymentStatus;
                    _logger.LogInformation(
                        "📝 Admin explicitly set PaymentStatus to: {PaymentStatus}",
                        newPaymentStatus);
                }
                else
                {
                    // Auto-determine based on Status
                    newPaymentStatus = dto.Status switch
                    {
                        "Confirmed" => "Paid",  // ✅ Confirmed = đã thanh toán
                        "Cancelled" => oldPaymentStatus == "Paid" ? "Refunded" : oldPaymentStatus,  // Refund nếu đã paid
                        "Expired" => oldPaymentStatus,  // Giữ nguyên
                        "Pending" => "Pending",
                        _ => oldPaymentStatus
                    };

                    _logger.LogInformation(
                        "🤖 Auto-determined PaymentStatus: {OldPaymentStatus} → {NewPaymentStatus} (based on Status: {Status})",
                        oldPaymentStatus, newPaymentStatus, dto.Status);
                }

                // Step 4: Determine PaymentMethod (auto or manual override)
                string newPaymentMethod = booking.PaymentMethod;

                if (!string.IsNullOrWhiteSpace(dto.PaymentMethod))
                {
                    // Admin explicitly set PaymentMethod
                    newPaymentMethod = dto.PaymentMethod;
                    _logger.LogInformation(
                        "📝 Admin explicitly set PaymentMethod to: {PaymentMethod}",
                        newPaymentMethod);
                }
                else if (dto.Status == "Confirmed" && newPaymentStatus == "Paid")
                {
                    // If changing to Confirmed/Paid and no method specified, default to Cash
                    if (string.IsNullOrWhiteSpace(booking.PaymentMethod) || booking.PaymentMethod == "Cash")
                    {
                        newPaymentMethod = "Cash";
                        _logger.LogInformation(
                            "🤖 Auto-set PaymentMethod to Cash (Confirmed/Paid status)");
                    }
                    // Otherwise keep existing payment method
                }

                // Step 5: Handle PaymentTransactionId
                string? newTransactionId = booking.PaymentTransactionId;

                if (!string.IsNullOrWhiteSpace(dto.PaymentTransactionId))
                {
                    newTransactionId = dto.PaymentTransactionId;
                    _logger.LogInformation(
                        "📝 Admin set PaymentTransactionId: {TransactionId}",
                        newTransactionId);
                }
                else if (dto.Status == "Confirmed" && newPaymentStatus == "Paid")
                {
                    // Generate transaction ID if not provided
                    if (string.IsNullOrWhiteSpace(newTransactionId))
                    {
                        newTransactionId = $"ADMIN_{bookingId}_{DateTime.UtcNow:yyyyMMddHHmmss}";
                        _logger.LogInformation(
                            "🤖 Auto-generated PaymentTransactionId: {TransactionId}",
                            newTransactionId);
                    }
                }

                // Step 6: Handle ShowtimeService seat operations based on status transition
                var seatIds = await _bookingDetailService.GetSeatIdsByBookingIdAsync(bookingId);

                switch (dto.Status)
                {
                    case "Confirmed":
                        // ANY → Confirmed: Need to confirm/reserve seats
                        if (oldStatus != "Confirmed")
                        {
                            _logger.LogInformation("🎫 Confirming seats for status change: {OldStatus} → Confirmed", oldStatus);

                            // If transitioning from Cancelled/Expired, need to re-reserve first
                            if (oldStatus == "Cancelled" || oldStatus == "Expired")
                            {
                                _logger.LogWarning(
                                    "⚠️ Transitioning from {OldStatus} to Confirmed. " +
                                    "Admin should verify seat availability in ShowtimeService first!",
                                    oldStatus);

                                // Try to reserve seats first (may fail if seats taken)
                                var confirmRequest = new ConfirmBookingRequestDto
                                {
                                    BookingId = bookingId,
                                    SeatIds = seatIds,
                                    UserId = booking.UserId
                                };

                                bool confirmed = await _showtimeClient.ConfirmBookingAsync(
                                    booking.ShowtimeId,
                                    confirmRequest);

                                if (!confirmed)
                                {
                                    _logger.LogError(
                                        "❌ Failed to confirm seats. Seats may be already taken. " +
                                        "Please check ShowtimeService.");
                                    await _unitOfWork.RollbackTransactionAsync();
                                    return null;
                                }
                            }
                            else if (oldStatus == "Pending")
                            {
                                // Pending → Confirmed: Normal flow
                                var confirmRequest = new ConfirmBookingRequestDto
                                {
                                    BookingId = bookingId,
                                    SeatIds = seatIds,
                                    UserId = booking.UserId
                                };

                                bool confirmed = await _showtimeClient.ConfirmBookingAsync(
                                    booking.ShowtimeId,
                                    confirmRequest);

                                if (!confirmed)
                                {
                                    _logger.LogError("❌ Failed to confirm seats in ShowtimeService");
                                    await _unitOfWork.RollbackTransactionAsync();
                                    return null;
                                }
                            }

                            // Generate tickets if not exist
                            if (!booking.Tickets.Any())
                            {
                                await _ticketService.GenerateTicketsAsync(booking);
                                _logger.LogInformation("🎟️ Generated tickets for Booking {BookingId}", bookingId);
                            }
                            else
                            {
                                // Reactivate existing tickets if they were invalidated
                                foreach (var ticket in booking.Tickets)
                                {
                                    if (ticket.Status == "Cancelled" || ticket.Status == "Expired")
                                    {
                                        ticket.Status = "Active";
                                        ticket.UpdatedAt = DateTime.UtcNow;
                                    }
                                }
                                _logger.LogInformation("🔄 Reactivated existing tickets for Booking {BookingId}", bookingId);
                            }

                            booking.ConfirmedAt = DateTime.UtcNow;
                        }
                        break;

                    case "Cancelled":
                        // ANY → Cancelled: Release/cancel seats
                        if (oldStatus != "Cancelled")
                        {
                            _logger.LogInformation("🚫 Cancelling seats for status change: {OldStatus} → Cancelled", oldStatus);

                            if (oldStatus == "Confirmed" || oldStatus == "Pending")
                            {
                                var cancelRequest = new CancelBookingRequestDto
                                {
                                    BookingId = bookingId,
                                    SeatIds = seatIds
                                };

                                bool cancelled = await _showtimeClient.CancelBookingAsync(
                                    booking.ShowtimeId,
                                    cancelRequest);

                                if (!cancelled)
                                {
                                    _logger.LogWarning("⚠️ Failed to cancel seats, but continuing...");
                                }
                            }

                            // Invalidate tickets
                            await _ticketService.InvalidateTicketsAsync(bookingId);

                            booking.CancelledAt = DateTime.UtcNow;
                            booking.CancelReason = dto.Reason ?? "Admin manual cancellation";

                            // Handle refund if needed
                            if (newPaymentStatus == "Refunded" && oldPaymentStatus == "Paid")
                            {
                                await _paymentHistoryService.RecordRefundAsync(
                                    bookingId,
                                    booking.TotalPrice,
                                    dto.Reason ?? "Admin refund");

                                _logger.LogInformation(
                                    "💰 Recorded refund of {Amount}đ for Booking {BookingId}",
                                    booking.TotalPrice, bookingId);
                            }
                        }
                        break;

                    case "Expired":
                        // ANY → Expired: Release seats
                        if (oldStatus != "Expired")
                        {
                            _logger.LogInformation("⏰ Expiring seats for status change: {OldStatus} → Expired", oldStatus);

                            if (oldStatus == "Pending" || oldStatus == "Confirmed")
                            {
                                var cancelRequest = new CancelBookingRequestDto
                                {
                                    BookingId = bookingId,
                                    SeatIds = seatIds
                                };

                                await _showtimeClient.CancelBookingAsync(
                                    booking.ShowtimeId,
                                    cancelRequest);
                            }

                            // Invalidate tickets
                            await _ticketService.InvalidateTicketsAsync(bookingId);
                        }
                        break;

                    case "Pending":
                        // ANY → Pending: Complex scenario
                        if (oldStatus == "Confirmed")
                        {
                            _logger.LogWarning(
                                "⚠️ Reverting Confirmed → Pending. This may require manual seat adjustment in ShowtimeService!");
                            // Could potentially try to revert seats from Sold → Reserved
                            // But this is risky and not recommended in production
                        }
                        break;
                }

                // Step 7: Update booking with all fields
                booking.Status = dto.Status;
                booking.PaymentStatus = newPaymentStatus;
                booking.PaymentMethod = newPaymentMethod;
                booking.PaymentTransactionId = newTransactionId;
                booking.UpdatedAt = DateTime.UtcNow;

                // Add admin note
                if (!string.IsNullOrWhiteSpace(dto.Reason))
                {
                    booking.Notes = (booking.Notes ?? "") +
                        $"\n[Admin {DateTime.UtcNow:yyyy-MM-dd HH:mm}] " +
                        $"Status: {oldStatus} → {dto.Status}, " +
                        $"PaymentStatus: {oldPaymentStatus} → {newPaymentStatus}, " +
                        $"PaymentMethod: {oldPaymentMethod} → {newPaymentMethod}. " +
                        $"Reason: {dto.Reason}";
                }

                await _unitOfWork.Bookings.UpdateAsync(booking);

                // Step 8: Create payment history log
                await _paymentHistoryService.CreatePaymentHistoryAsync(
                    bookingId,
                    newPaymentStatus,
                    0, // No amount change in this operation
                    newPaymentMethod,
                    newTransactionId,
                    $"Admin changed status: {oldStatus} → {dto.Status}, " +
                    $"PaymentStatus: {oldPaymentStatus} → {newPaymentStatus}, " +
                    $"PaymentMethod: {oldPaymentMethod} → {newPaymentMethod}. " +
                    $"Reason: {dto.Reason ?? "N/A"}");

                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ [ADMIN] Updated Booking {BookingId}: " +
                    "Status [{OldStatus} → {NewStatus}], " +
                    "PaymentStatus [{OldPayment} → {NewPayment}], " +
                    "PaymentMethod [{OldMethod} → {NewMethod}]",
                    bookingId, oldStatus, dto.Status,
                    oldPaymentStatus, newPaymentStatus,
                    oldPaymentMethod, newPaymentMethod);

                // Step 9: Reload booking to get updated data
                var updatedBooking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);
                return updatedBooking != null ? MapToBookingDto(updatedBooking) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating booking status");
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        #endregion

        public Task<bool> RefundBookingAsync(int bookingId, RefundBookingDto dto)
        {
            throw new NotImplementedException("TODO: Implement Admin API");
        }

        #region API #16: DELETE BOOKING (Admin)

        /// <summary>
        /// API #16: Xóa booking (Hard delete - Admin only)
        /// Chỉ được xóa nếu Status: Cancelled hoặc Expired
        /// </summary>
        public async Task<bool> DeleteBookingAsync(int bookingId)
        {
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "🗑️ [ADMIN] Attempting to delete Booking {BookingId}",
                    bookingId);

                // Step 1: Validate booking exists
                var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} không tồn tại", bookingId);
                    return false;
                }

                // Step 2: Check status - chỉ delete nếu Cancelled hoặc Expired
                if (booking.Status != "Cancelled" && booking.Status != "Expired")
                {
                    _logger.LogWarning(
                        "❌ Cannot delete Booking {BookingId} with status {Status}. Only Cancelled/Expired bookings can be deleted.",
                        bookingId, booking.Status);
                    return false;
                }

                // Step 3: Check if seats are already released
                // (Should be released already, but double-check)
                if (booking.Status == "Cancelled" || booking.Status == "Expired")
                {
                    var seatIds = await _bookingDetailService.GetSeatIdsByBookingIdAsync(bookingId);

                    if (seatIds.Any())
                    {
                        var cancelRequest = new CancelBookingRequestDto
                        {
                            BookingId = bookingId,
                            SeatIds = seatIds
                        };

                        // Ensure seats are released (idempotent operation)
                        await _showtimeClient.CancelBookingAsync(
                            booking.ShowtimeId,
                            cancelRequest);
                    }
                }

                // Step 4: Delete related entities (cascade should handle this, but explicit is safer)
                // EF Core with DeleteBehavior.Cascade will auto-delete:
                // - BookingDetails
                // - Tickets
                // - PaymentHistories

                // Step 5: Delete booking
                bool deleted = await _unitOfWork.Bookings.DeleteAsync(bookingId);

                if (!deleted)
                {
                    _logger.LogError("❌ Failed to delete Booking {BookingId}", bookingId);
                    await _unitOfWork.RollbackTransactionAsync();
                    return false;
                }

                await _unitOfWork.SaveChangesAsync();
                await _unitOfWork.CommitTransactionAsync();

                _logger.LogInformation(
                    "✅ [ADMIN] Successfully deleted Booking {BookingId} and all related data",
                    bookingId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error deleting booking {BookingId}", bookingId);
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        #endregion

        #region MAPPING HELPER - BookingDto

        /// <summary>
        /// Map Booking entity → BookingDto (for list view)
        /// </summary>
        private BookingDto MapToBookingDto(Booking booking)
        {
            return new BookingDto
            {
                BookingId = booking.BookingId,
                UserId = booking.UserId,
                UserEmail = booking.UserEmail,
                UserFullName = booking.UserFullName,
                UserPhoneNumber = booking.UserPhoneNumber,

                ShowtimeId = booking.ShowtimeId,
                MovieId = booking.MovieId,
                MovieTitle = booking.MovieTitle,
                CinemaId = booking.CinemaId,
                CinemaName = booking.CinemaName,
                RoomId = booking.RoomId,
                RoomName = booking.RoomName,
                ShowDate = booking.ShowDate,

                TotalPrice = booking.TotalPrice,
                TotalSeats = booking.TotalSeats,
                Status = booking.Status,
                PaymentStatus = booking.PaymentStatus,
                PaymentMethod = booking.PaymentMethod,

                BookingDate = booking.BookingDate,
                ExpiresAt = booking.ExpiresAt,
                ConfirmedAt = booking.ConfirmedAt,
                CancelledAt = booking.CancelledAt,

                Notes = booking.Notes
            };
        }

        #endregion

        #region INTERNAL APIs (Stub - TODO)

        #region API #17: VALIDATE BOOKING (Internal)

        /// <summary>
        /// API #17: Validate booking cho các services khác
        /// Use case:
        /// - PaymentService verify trước khi process payment
        /// - ShowtimeService check trước khi confirm/release seats
        /// - NotificationService verify trước khi gửi email
        /// </summary>
        public async Task<BookingValidationDto> ValidateBookingAsync(int bookingId)
        {
            try
            {
                _logger.LogInformation(
                    "🔍 [INTERNAL] Validating Booking {BookingId}",
                    bookingId);

                // Step 1: Get booking
                var booking = await _unitOfWork.Bookings.GetByIdAsync(bookingId);

                if (booking == null)
                {
                    _logger.LogWarning("❌ Booking {BookingId} không tồn tại", bookingId);
                    return new BookingValidationDto
                    {
                        IsValid = false,
                        ErrorMessage = "Booking không tồn tại",
                        BookingId = bookingId
                    };
                }

                // Step 2: Check if expired (but not yet marked as Expired)
                bool isExpired = booking.Status == "Pending" && DateTime.UtcNow > booking.ExpiresAt;

                // Step 3: Validate based on status
                bool isValid = true;
                string? errorMessage = null;

                switch (booking.Status)
                {
                    case "Pending":
                        if (isExpired)
                        {
                            isValid = false;
                            errorMessage = "Booking đã hết hạn";
                        }
                        break;

                    case "Confirmed":
                        // Valid for most operations
                        break;

                    case "Cancelled":
                        isValid = false;
                        errorMessage = "Booking đã bị hủy";
                        break;

                    case "Expired":
                        isValid = false;
                        errorMessage = "Booking đã hết hạn";
                        break;

                    default:
                        isValid = false;
                        errorMessage = $"Trạng thái không hợp lệ: {booking.Status}";
                        break;
                }

                // Step 4: Build response
                var result = new BookingValidationDto
                {
                    IsValid = isValid,
                    ErrorMessage = errorMessage,
                    BookingId = booking.BookingId,
                    UserId = booking.UserId,
                    ShowtimeId = booking.ShowtimeId,
                    Status = booking.Status,
                    PaymentStatus = booking.PaymentStatus,
                    TotalPrice = booking.TotalPrice,
                    TotalSeats = booking.TotalSeats,
                    BookingDate = booking.BookingDate,
                    ExpiresAt = booking.ExpiresAt,
                    ConfirmedAt = booking.ConfirmedAt
                };

                _logger.LogInformation(
                    "✅ [INTERNAL] Booking {BookingId} validation: IsValid={IsValid}, Status={Status}",
                    bookingId, isValid, booking.Status);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error validating booking {BookingId}", bookingId);

                return new BookingValidationDto
                {
                    IsValid = false,
                    ErrorMessage = "Lỗi khi validate booking",
                    BookingId = bookingId
                };
            }
        }

        #endregion

        public Task<BookingDto?> GetBookingByTransactionIdAsync(string transactionId)
        {
            throw new NotImplementedException("TODO: Implement Internal API");
        }

        #region API #19: EXPIRE PENDING BOOKINGS (Background Job)

        /// <summary>
        /// API #19: Expire pending bookings (Background job)
        /// Flow:
        /// 1. Find bookings: Status=Pending & ExpiresAt < now
        /// 2. For each booking:
        ///    - Get seat IDs
        ///    - Release seats in ShowtimeService (call cancel API)
        ///    - Update Status: Expired
        ///    - Invalidate tickets (if any)
        /// 3. Return statistics
        /// </summary>
        public async Task<ExpireBookingsResultDto> ExpirePendingBookingsAsync()
        {
            var startTime = DateTime.UtcNow;
            var result = new ExpireBookingsResultDto
            {
                ExecutedAt = startTime,
                TotalExpired = 0,
                SuccessCount = 0,
                FailureCount = 0
            };

            try
            {
                _logger.LogInformation("⏰ [BACKGROUND JOB] Starting expire pending bookings job...");

                // Step 1: Find expired pending bookings
                var now = DateTime.UtcNow;
                var expiredBookings = await _unitOfWork.Bookings.GetExpiredPendingBookingsAsync(now);

                result.TotalExpired = expiredBookings.Count;

                if (expiredBookings.Count == 0)
                {
                    _logger.LogInformation("✅ No expired bookings found");
                    result.ExecutionTimeSeconds = (DateTime.UtcNow - startTime).TotalSeconds;
                    return result;
                }

                _logger.LogInformation(
                    "🔍 Found {Count} expired pending bookings to process",
                    expiredBookings.Count);

                // Step 2: Process each booking
                foreach (var booking in expiredBookings)
                {
                    try
                    {
                        _logger.LogInformation(
                            "⏳ Processing expired Booking {BookingId} (Expires: {ExpiresAt})",
                            booking.BookingId, booking.ExpiresAt);

                        // Step 2.1: Get seat IDs
                        var seatIds = await _bookingDetailService.GetSeatIdsByBookingIdAsync(booking.BookingId);

                        // Step 2.2: Release seats in ShowtimeService
                        if (seatIds.Any())
                        {
                            var cancelRequest = new CancelBookingRequestDto
                            {
                                BookingId = booking.BookingId,
                                SeatIds = seatIds
                            };

                            try
                            {
                                bool seatsReleased = await _showtimeClient.CancelBookingAsync(
                                    booking.ShowtimeId,
                                    cancelRequest);

                                if (!seatsReleased)
                                {
                                    _logger.LogWarning(
                                        "⚠️ Failed to release seats for Booking {BookingId}, but continuing...",
                                        booking.BookingId);
                                }
                                else
                                {
                                    _logger.LogInformation(
                                        "✅ Released {Count} seats for Booking {BookingId}",
                                        seatIds.Count, booking.BookingId);
                                }
                            }
                            catch (Exception seatEx)
                            {
                                _logger.LogError(seatEx,
                                    "❌ Error releasing seats for Booking {BookingId}",
                                    booking.BookingId);
                                // Continue anyway - booking will still be expired
                            }
                        }

                        // Step 2.3: Update booking status
                        booking.Status = "Expired";
                        booking.UpdatedAt = DateTime.UtcNow;
                        booking.Notes = (booking.Notes ?? "") +
                            $"\n[Auto-Expired at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] " +
                            $"Booking expired after reservation timeout ({booking.ExpiresAt})";

                        await _unitOfWork.Bookings.UpdateAsync(booking);

                        // Step 2.4: Invalidate tickets (if any exist)
                        try
                        {
                            await _ticketService.InvalidateTicketsAsync(booking.BookingId);
                        }
                        catch (Exception ticketEx)
                        {
                            _logger.LogWarning(ticketEx,
                                "⚠️ Error invalidating tickets for Booking {BookingId} (may not have tickets yet)",
                                booking.BookingId);
                            // Not critical - pending bookings usually don't have tickets
                        }

                        // Step 2.5: Create payment history log
                        await _paymentHistoryService.CreatePaymentHistoryAsync(
                            booking.BookingId,
                            "Expired",
                            0, // No amount
                            booking.PaymentMethod,
                            null,
                            $"Booking auto-expired after reservation timeout. Original expiry: {booking.ExpiresAt}");

                        await _unitOfWork.SaveChangesAsync();

                        result.SuccessCount++;

                        _logger.LogInformation(
                            "✅ Successfully expired Booking {BookingId}",
                            booking.BookingId);
                    }
                    catch (Exception bookingEx)
                    {
                        result.FailureCount++;
                        _logger.LogError(bookingEx,
                            "❌ Error processing Booking {BookingId}",
                            booking.BookingId);

                        // Continue with next booking
                    }
                }

                result.ExecutionTimeSeconds = (DateTime.UtcNow - startTime).TotalSeconds;

                _logger.LogInformation(
                    "✅ [BACKGROUND JOB] Completed expire job: " +
                    "Total={Total}, Success={Success}, Failed={Failed}, Duration={Duration}s",
                    result.TotalExpired, result.SuccessCount, result.FailureCount,
                    result.ExecutionTimeSeconds);

                return result;
            }
            catch (Exception ex)
            {
                result.ExecutionTimeSeconds = (DateTime.UtcNow - startTime).TotalSeconds;

                _logger.LogError(ex, "❌ Fatal error in expire bookings job");
                throw;
            }
        }

        #endregion

        public Task<BookingSeatInfoDto?> GetBookingSeatsInfoAsync(int bookingId)
        {
            throw new NotImplementedException("TODO: Implement Internal API");
        }

        #endregion
    }
}