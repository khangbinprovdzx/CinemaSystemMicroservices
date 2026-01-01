using System.Net;
using System.Text.Json;

namespace UserService.Middleware
{
    public class GlobalExceptionHandler
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(RequestDelegate next, ILogger<GlobalExceptionHandler> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception occurred: {Message}", ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";
            
            var statusCode = HttpStatusCode.InternalServerError;
            var message = "Đã xảy ra lỗi hệ thống";
            var errorDetails = exception.Message;

            // Xử lý các loại exception cụ thể
            switch (exception)
            {
                case KeyNotFoundException:
                    statusCode = HttpStatusCode.NotFound;
                    message = "Không tìm thấy dữ liệu";
                    break;
                    
                case UnauthorizedAccessException:
                    statusCode = HttpStatusCode.Unauthorized;
                    message = "Không có quyền truy cập";
                    break;
                    
                case ArgumentException:
                    statusCode = HttpStatusCode.BadRequest;
                    message = "Dữ liệu không hợp lệ";
                    break;
                    
                case InvalidOperationException:
                    statusCode = HttpStatusCode.BadRequest;
                    message = "Thao tác không hợp lệ";
                    break;
            }

            context.Response.StatusCode = (int)statusCode;

            var response = new
            {
                success = false,
                message = message,
                error = errorDetails,
                statusCode = (int)statusCode,
                timestamp = DateTime.UtcNow
            };

            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            return context.Response.WriteAsJsonAsync(response, options);
        }
    }
}