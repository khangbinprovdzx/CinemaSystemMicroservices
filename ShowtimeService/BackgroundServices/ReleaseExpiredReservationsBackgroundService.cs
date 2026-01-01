using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShowtimeService.Services.Interface;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ShowtimeService.BackgroundServices
{
    /// <summary>
    /// Background Service tự động release các reservation đã hết hạn
    /// Chạy mỗi 2 phút
    /// </summary>
    public class ReleaseExpiredReservationsBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReleaseExpiredReservationsBackgroundService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromMinutes(2); // Chạy mỗi 2 phút

        public ReleaseExpiredReservationsBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<ReleaseExpiredReservationsBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("⏰ ReleaseExpiredReservationsBackgroundService started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ReleaseExpiredReservationsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error in ReleaseExpiredReservationsBackgroundService");
                }

                // Chờ 2 phút trước khi chạy lại
                await Task.Delay(_interval, stoppingToken);
            }

            _logger.LogInformation("⏰ ReleaseExpiredReservationsBackgroundService stopped");
        }

        private async Task ReleaseExpiredReservationsAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var seatService = scope.ServiceProvider.GetRequiredService<IShowtimeSeatService>();

            try
            {
                _logger.LogInformation("🔍 Checking for expired reservations...");

                var releasedCount = await seatService.ReleaseExpiredReservationsAsync();

                if (releasedCount > 0)
                {
                    _logger.LogInformation(
                        "✅ Released {Count} expired reservations at {Time}",
                        releasedCount,
                        DateTime.UtcNow.ToString("HH:mm:ss"));
                }
                else
                {
                    _logger.LogDebug("✅ No expired reservations found");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error releasing expired reservations");
            }
        }
    }
}