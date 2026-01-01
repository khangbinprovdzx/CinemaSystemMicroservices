using BookingService.Services.Interface;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace BookingService.BackgroundServices
{
    /// <summary>
    /// Background service tự động expire pending bookings
    /// Chạy mỗi 2 phút (configurable)
    /// </summary>
    public class ExpireBookingsBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ExpireBookingsBackgroundService> _logger;
        private readonly int _intervalMinutes;

        public ExpireBookingsBackgroundService(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            ILogger<ExpireBookingsBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            
            // Đọc interval từ config (default: 2 phút)
            _intervalMinutes = configuration.GetValue<int>(
                "BookingSettings:AutoExpireCheckIntervalMinutes", 2);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "⏰ ExpireBookingsBackgroundService started. " +
                "Running every {Interval} minute(s)",
                _intervalMinutes);

            // Đợi 30s sau khi start để service khác khởi động xong
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation(
                        "🔄 [BACKGROUND] Executing expire pending bookings job...");

                    // Tạo scope mới cho mỗi lần chạy (vì BackgroundService là singleton)
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var bookingService = scope.ServiceProvider
                            .GetRequiredService<IBookingService>();

                        // Gọi API #19
                        var result = await bookingService.ExpirePendingBookingsAsync();

                        _logger.LogInformation(
                            "✅ [BACKGROUND] Job completed: " +
                            "Total={Total}, Success={Success}, Failed={Failed}, Duration={Duration}s",
                            result.TotalExpired, result.SuccessCount, 
                            result.FailureCount, result.ExecutionTimeSeconds);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, 
                        "❌ [BACKGROUND] Error in expire bookings job. " +
                        "Will retry in {Interval} minute(s)", 
                        _intervalMinutes);
                }

                // Chờ interval trước khi chạy lần tiếp theo
                await Task.Delay(
                    TimeSpan.FromMinutes(_intervalMinutes), 
                    stoppingToken);
            }

            _logger.LogInformation("⏹️ ExpireBookingsBackgroundService stopped");
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🚀 Starting ExpireBookingsBackgroundService...");
            await base.StartAsync(cancellationToken);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🛑 Stopping ExpireBookingsBackgroundService...");
            await base.StopAsync(cancellationToken);
        }
    }
}