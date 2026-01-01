using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using BookingService.DTOs.Internal;
using BookingService.Services.Interface;
using Microsoft.Extensions.Logging;
using QRCoder;

namespace BookingService.Services
{
    /// <summary>
    /// Service tạo mã QR cho vé điện tử
    /// </summary>
    public class QRCodeService : IQRCodeService
    {
        private readonly ILogger<QRCodeService> _logger;
        private const int QR_SIZE_PIXELS = 300; // Kích thước QR code
        private const int QR_BORDER_SIZE = 2;   // Border width

        public QRCodeService(ILogger<QRCodeService> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Tạo QR code từ ticket code (đơn giản)
        /// </summary>
        public async Task<string> GenerateQRCodeAsync(string ticketCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ticketCode))
                {
                    throw new ArgumentException("Ticket code không được rỗng", nameof(ticketCode));
                }

                // Tạo QR data với format JSON đơn giản
                var qrData = JsonSerializer.Serialize(new
                {
                    ticketCode = ticketCode,
                    timestamp = DateTime.UtcNow.ToString("o")
                });

                return await GenerateQRCodeBase64Async(qrData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo QR code cho ticket {TicketCode}", ticketCode);
                throw;
            }
        }

        /// <summary>
        /// Tạo QR code với đầy đủ thông tin
        /// </summary>
        public async Task<string> GenerateQRCodeAsync(QRCodeGenerationDto dto)
        {
            try
            {
                if (dto == null)
                    throw new ArgumentNullException(nameof(dto));

                if (string.IsNullOrWhiteSpace(dto.TicketCode))
                    throw new ArgumentException("TicketCode không được rỗng");

                // Serialize DTO thành JSON
                var qrData = JsonSerializer.Serialize(new
                {
                    ticketCode = dto.TicketCode,
                    ticketId = dto.TicketId,
                    bookingId = dto.BookingId,
                    showtimeId = dto.ShowtimeId,
                    seatLabel = dto.SeatLabel,
                    userName = dto.UserFullName,
                    generatedAt = DateTime.UtcNow.ToString("o")
                });

                _logger.LogInformation(
                    "Tạo QR code cho ticket {TicketCode}, Booking {BookingId}, Seat {Seat}",
                    dto.TicketCode, dto.BookingId, dto.SeatLabel);

                return await GenerateQRCodeBase64Async(qrData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo QR code cho ticket {TicketCode}", dto.TicketCode);
                throw;
            }
        }

        /// <summary>
        /// Validate QR code format (kiểm tra xem có phải Base64 hợp lệ không)
        /// </summary>
        public bool ValidateQRCodeFormat(string qrCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(qrCode))
                    return false;

                // Check if starts with data:image/png;base64,
                if (!qrCode.StartsWith("data:image/png;base64,"))
                    return false;

                // Try decode Base64
                var base64Data = qrCode.Replace("data:image/png;base64,", "");
                var bytes = Convert.FromBase64String(base64Data);

                return bytes.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Core method: Generate QR code và return Base64 string
        /// </summary>
        private async Task<string> GenerateQRCodeBase64Async(string data)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // Tạo QR Code generator
                    var qrGenerator = new QRCodeGenerator();
                    var qrCodeData = qrGenerator.CreateQrCode(
                        data,
                        QRCodeGenerator.ECCLevel.Q); // Error correction level

                    // Tạo bitmap từ QR code data
                    var qrCode = new PngByteQRCode(qrCodeData);
                    var qrCodeBytes = qrCode.GetGraphic(pixelsPerModule: 10);

                    // Convert to Base64
                    var base64String = Convert.ToBase64String(qrCodeBytes);

                    // Return with data URI scheme
                    return $"data:image/png;base64,{base64String}";
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi generate QR code bitmap");
                    throw;
                }
            });
        }

        /// <summary>
        /// Helper: Decode QR data (for testing/debugging)
        /// </summary>
        public string? DecodeQRCodeData(string base64QRCode)
        {
            try
            {
                // Remove data URI prefix
                var base64Data = base64QRCode.Replace("data:image/png;base64,", "");
                var bytes = Convert.FromBase64String(base64Data);

                // Note: QRCoder không có decoder built-in
                // Cần dùng thư viện khác như ZXing.Net để decode
                _logger.LogWarning("QR decode feature chưa implement - cần ZXing.Net");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi decode QR code");
                return null;
            }
        }
    }
}