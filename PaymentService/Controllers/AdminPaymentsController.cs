using Microsoft.AspNetCore.Mvc;
using PaymentService.DTOs.Request;
using PaymentService.Services;
using PaymentService.Helpers; 
using System.Security.Claims;

namespace PaymentService.Controllers
{
    [ApiController]
    [Route("api/admin/payments")]
    public class AdminPaymentsController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly ILogger<AdminPaymentsController> _logger;

        public AdminPaymentsController(
            IPaymentService paymentService,
            ILogger<AdminPaymentsController> logger)
        {
            _paymentService = paymentService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetPayments([FromQuery] PaymentFilterDto filter)
        {
            try
            {
                // ✅ Kiểm tra role Admin/Staff
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    _logger.LogWarning(
                        "User {Email} tried to access admin payments without permission",
                        User.FindFirst(ClaimTypes.Email)?.Value);
                    
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. Admin or Staff role required." 
                    });
                }

                _logger.LogInformation(
                    "[ADMIN] {Email} getting payments: Page={Page}, Status={Status}",
                    JwtHelper.GetUserEmail(HttpContext), filter.PageNumber, filter.PaymentStatus);

                var result = await _paymentService.GetPaymentsAsync(filter);

                return Ok(new
                {
                    success = true,
                    data = result.Data,
                    pagination = new
                    {
                        result.TotalCount,
                        result.PageNumber,
                        result.PageSize,
                        result.TotalPages,
                        result.HasPreviousPage,
                        result.HasNextPage
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ADMIN] Error getting payments");
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        [HttpPost("{id}/confirm")]
        public async Task<IActionResult> ManualConfirmPayment(int id, [FromBody] ManualConfirmPaymentDto dto)
        {
            try
            {
                // ✅ Kiểm tra role Admin/Staff
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. Admin or Staff role required." 
                    });
                }

                // ✅ Lấy userId từ JWT token
                var adminUserId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(adminUserId))
                {
                    return Unauthorized(new { success = false, message = "Invalid token" });
                }

                _logger.LogInformation(
                    "[ADMIN] Manual confirm payment {PaymentId} by {AdminId} ({Email})",
                    id, adminUserId, JwtHelper.GetUserEmail(HttpContext));

                var success = await _paymentService.ManualConfirmPaymentAsync(id, dto, adminUserId);

                if (!success)
                    return BadRequest(new { success = false, message = "Cannot confirm this payment" });

                return Ok(new { success = true, message = "Payment confirmed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ADMIN] Error confirming payment {PaymentId}", id);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        [HttpPost("{id}/refund")]
        public async Task<IActionResult> ManualRefundPayment(int id, [FromBody] ManualRefundDto dto)
        {
            try
            {
                // ✅ Kiểm tra role Admin/Staff
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. Admin or Staff role required." 
                    });
                }

                // ✅ Lấy userId từ JWT token
                var adminUserId = JwtHelper.GetUserId(HttpContext);
                if (string.IsNullOrEmpty(adminUserId))
                {
                    return Unauthorized(new { success = false, message = "Invalid token" });
                }

                _logger.LogInformation(
                    "[ADMIN] Manual refund payment {PaymentId}, Amount={Amount} by {AdminId} ({Email})",
                    id, dto.RefundAmount, adminUserId, JwtHelper.GetUserEmail(HttpContext));

                var success = await _paymentService.ManualRefundPaymentAsync(id, dto, adminUserId);

                if (!success)
                    return BadRequest(new { success = false, message = "Cannot refund this payment" });

                return Ok(new
                {
                    success = true,
                    message = $"Payment refunded successfully: {dto.RefundAmount} VND"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ADMIN] Error refunding payment {PaymentId}", id);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics(
            [FromQuery] DateTime? fromDate, 
            [FromQuery] DateTime? toDate)
        {
            try
            {
                // ✅ Kiểm tra role
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. Admin or Staff role required." 
                    });
                }

                var from = fromDate ?? DateTime.UtcNow.AddMonths(-1);
                var to = toDate ?? DateTime.UtcNow;

                _logger.LogInformation(
                    "[ADMIN] {Email} getting statistics from {From} to {To}", 
                    JwtHelper.GetUserEmail(HttpContext), from, to);

                var stats = await _paymentService.GetPaymentStatisticsAsync(from, to);

                return Ok(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ADMIN] Error getting statistics");
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        [HttpGet("revenue-report")]
        public async Task<IActionResult> GetRevenueReport(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] string groupBy = "day")
        {
            try
            {
                // ✅ Kiểm tra role
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (role != "Admin" && role != "Staff")
                {
                    return StatusCode(403, new 
                    { 
                        success = false, 
                        message = "Access denied. Admin or Staff role required." 
                    });
                }

                var from = fromDate ?? DateTime.UtcNow.AddMonths(-1);
                var to = toDate ?? DateTime.UtcNow;

                _logger.LogInformation(
                    "[ADMIN] {Email} getting revenue report from {From} to {To}, GroupBy={GroupBy}",
                    JwtHelper.GetUserEmail(HttpContext), from, to, groupBy);

                var report = await _paymentService.GetRevenueReportAsync(from, to, groupBy);

                return Ok(new { success = true, data = report });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ADMIN] Error getting revenue report");
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }
    }
}