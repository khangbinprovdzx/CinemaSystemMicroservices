using System.Threading.Tasks;

namespace BookingService.Services.Interface
{
    /// <summary>
    /// QR Code service - Tạo mã QR cho vé
    /// </summary>
    public interface IQRCodeService
    {
        /// <summary>
        /// Tạo QR code từ ticket code
        /// </summary>
        Task<string> GenerateQRCodeAsync(string ticketCode);

        /// <summary>
        /// Tạo QR code với custom data
        /// </summary>
        Task<string> GenerateQRCodeAsync(DTOs.Internal.QRCodeGenerationDto dto);

        /// <summary>
        /// Validate QR code format
        /// </summary>
        bool ValidateQRCodeFormat(string qrCode);
    }
}