using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Souqly.Business.Interfaces.Services.Hubs;

namespace Souqly.DataAccess.Services.Hubs;

public sealed class HubReplacementExpiryWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<HubReplacementExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var adminService = scope.ServiceProvider.GetRequiredService<IHubAdminService>();
                await adminService.ProcessExpiredReplacementsAsync(stoppingToken);
                await adminService.ProcessLateSellerOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Hub scheduled operations processing failed.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
