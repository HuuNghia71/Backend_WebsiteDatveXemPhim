using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._07_Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;

/// <summary>
/// Tự động kiểm tra và giải phóng các ghế giữ đã hết hạn 5 phút mỗi 10 giây,
/// đồng thời đẩy thông báo real-time tới các trình duyệt đang mở sơ đồ ghế.
/// </summary>
public class ExpiredHoldCleanupBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<SeatMapHub> _hubContext;
    private readonly ILogger<ExpiredHoldCleanupBackgroundService> _logger;

    public ExpiredHoldCleanupBackgroundService(
        IServiceScopeFactory scopeFactory,
        IHubContext<SeatMapHub> hubContext,
        ILogger<ExpiredHoldCleanupBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var giuGheService = scope.ServiceProvider.GetRequiredService<IGiuGheService>();
                var result = await giuGheService.CleanupExpiredHoldsAsync();

                if (result.SoGheDaDonDep > 0)
                {
                    foreach (var suatChieuId in result.AffectedSuatChieuIds)
                    {
                        await _hubContext.Clients
                            .Group(SeatMapHub.GetShowtimeGroup(suatChieuId))
                            .SendAsync("SeatMapUpdated", new
                            {
                                suatChieuId,
                                action = "expired"
                            }, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lỗi khi tự động dọn ghế giữ hết hạn.");
            }
        }
    }
}
