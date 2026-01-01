using Microsoft.AspNetCore.Mvc;
using PaymentService.Services;
using PaymentService.Helpers;
using System.Security.Claims;

namespace PaymentService.Controllers
{
    [ApiController]
    [Route("api/payments")]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly IInvoiceService _invoiceService;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(
            IPaymentService paymentService,
            IInvoiceService invoiceService,
            ILogger<PaymentsController> logger)
        {
            _paymentService = paymentService;
            _invoiceService = invoiceService;
            _logger = logger;
        }

        /// <summary>
        /// Get payment by ID (User phải sở hữu payment hoặc là Admin/Staff)
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPaymentById(int id)
        {
            try
            {
                var payment = await _paymentService.GetPaymentByIdAsync(id);

                if (payment == null)
                    return NotFound(new { success = false, message = "Payment not found" });

                // ✅ Kiểm tra quyền truy cập
                var userId = JwtHelper.GetUserId(HttpContext);
                var role = JwtHelper.GetUserRole(HttpContext);

                // Admin/Staff có thể xem tất cả
                // User chỉ xem payment của mình
                if (role != "Admin" && role != "Staff" && payment.UserId != userId)
                {
                    _logger.LogWarning(
                        "User {UserId} tried to access payment {PaymentId} of user {OwnerId}",
                        userId, id, payment.UserId);
                    
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. You can only view your own payments." 
                    });
                }

                return Ok(new { success = true, data = payment });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment {PaymentId}", id);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        /// <summary>
        /// Get payment by BookingId (User phải sở hữu booking)
        /// </summary>
        [HttpGet("booking/{bookingId}")]
        public async Task<IActionResult> GetPaymentByBookingId(int bookingId)
        {
            try
            {
                var payment = await _paymentService.GetPaymentByBookingIdAsync(bookingId);

                if (payment == null)
                    return NotFound(new { success = false, message = "Payment not found for this booking" });

                // ✅ Kiểm tra quyền truy cập
                var userId = JwtHelper.GetUserId(HttpContext);
                var role = JwtHelper.GetUserRole(HttpContext);

                if (role != "Admin" && role != "Staff" && payment.UserId != userId)
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. You can only view your own payments." 
                    });
                }

                return Ok(new { success = true, data = payment });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment for booking {BookingId}", bookingId);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        [HttpGet("{paymentId}/invoice")]
        public async Task<IActionResult> GetInvoiceByPaymentId(int paymentId)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByPaymentIdAsync(paymentId);

                if (invoice == null)
                    return NotFound(new { success = false, message = "Invoice not found" });

                // ✅ Kiểm tra quyền truy cập
                var userId = JwtHelper.GetUserId(HttpContext);
                var role = JwtHelper.GetUserRole(HttpContext);

                if (role != "Admin" && role != "Staff" && invoice.UserId != userId)
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. You can only view your own invoices." 
                    });
                }

                return Ok(new { success = true, data = invoice });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting invoice for payment {PaymentId}", paymentId);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        [HttpGet("booking/{bookingId}/invoice")]
        public async Task<IActionResult> GetInvoiceByBookingId(int bookingId)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByBookingIdAsync(bookingId);

                if (invoice == null)
                    return NotFound(new { success = false, message = "Invoice not found for this booking" });

                // ✅ Kiểm tra quyền truy cập
                var userId = JwtHelper.GetUserId(HttpContext);
                var role = JwtHelper.GetUserRole(HttpContext);

                if (role != "Admin" && role != "Staff" && invoice.UserId != userId)
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. You can only view your own invoices." 
                    });
                }

                return Ok(new { success = true, data = invoice });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting invoice for booking {BookingId}", bookingId);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }
    }
}