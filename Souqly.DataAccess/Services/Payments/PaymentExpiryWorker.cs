using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Souqly.Business.Interfaces.Services.Cart___Orders;

namespace Souqly.DataAccess.Services.Payments;

/// <summary>
/// Cancels online orders that were not paid within the 30-minute window and
/// returns their reserved stock to the shelves.
/// </summary>
public sealed class PaymentExpiryWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
                var expired = await orderService.ExpireAwaitingPaymentOrdersAsync();
                if (expired > 0)
                    logger.LogInformation("Expired {Count} unpaid order(s) and restored their stock.", expired);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Expiring unpaid orders failed.");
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
