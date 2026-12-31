using Analytics.Application.Features.Commands.RebuildAnalytics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;

namespace Analytics.Infrastructure.Services;

/// <summary>
/// Works out everyone's monthly totals again shortly after startup and then once a day, which
/// corrects totals that went wrong for any reason.
/// </summary>
public sealed class AnalyticsReconciliationService : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AnalyticsReconciliationService> _logger;

    public AnalyticsReconciliationService(
        IServiceScopeFactory scopeFactory,
        ILogger<AnalyticsReconciliationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(StartupDelay, stoppingToken);

            while (true)
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Recalculating monthly totals failed, will try again tomorrow");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        List<Guid> userIds;
        await using (var scope = _scopeFactory.CreateAsyncScope())
            userIds = await scope.ServiceProvider.GetRequiredService<ITransactionReadService>().GetAllUserIdsAsync(cancellationToken);

        foreach (var userId in userIds)
        {
            // A scope each, so one failure doesn't affect the others
            await using var scope = _scopeFactory.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<RebuildAnalyticsHandler>()
                    .Handle(new RebuildAnalyticsCommand(userId), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Often just a transaction that arrived at the same moment, whose event sets the total
                _logger.LogWarning(ex, "Could not recalculate the monthly totals of user {UserId}", userId);
            }
        }
    }
}
