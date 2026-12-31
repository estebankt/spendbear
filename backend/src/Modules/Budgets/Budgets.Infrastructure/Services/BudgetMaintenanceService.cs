using Budgets.Application.Features.Budgets.RecalculateBudget;
using Budgets.Application.Features.Budgets.RenewBudget;
using Budgets.Domain.Entities;
using Budgets.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Budgets.Infrastructure.Services;

/// <summary>
/// Renews budgets whose period ended, and works out the spending of budgets that never had
/// it done. Safe to run on several servers: only one of them can change a budget at a time.
/// </summary>
public sealed class BudgetMaintenanceService : BackgroundService
{
    private const int BatchSize = 100;
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BudgetMaintenanceService> _logger;

    public BudgetMaintenanceService(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<BudgetMaintenanceService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, _timeProvider);
        try
        {
            do
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Budget maintenance failed, will try again");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await ForEachAsync(
            (repository, ct) => repository.GetIdsNeverCalculatedAsync(BatchSize, ct),
            (services, id, ct) => services.GetRequiredService<RecalculateBudgetHandler>().Handle(id, ct),
            cancellationToken);

        // A budget that ended long ago is renewed once per missed period, until it reaches today
        await ForEachAsync(
            (repository, ct) => repository.GetIdsDueForRenewalAsync(
                Budget.RenewalCutoff(_timeProvider.GetUtcNow().UtcDateTime), BatchSize, ct),
            (services, id, ct) => services.GetRequiredService<RenewBudgetHandler>().Handle(id, ct),
            cancellationToken);
    }

    /// <summary>Repeats until there is nothing left to do, or a whole batch fails.</summary>
    private async Task ForEachAsync(
        Func<IBudgetRepository, CancellationToken, Task<List<Guid>>> getIds,
        Func<IServiceProvider, Guid, CancellationToken, Task> process,
        CancellationToken cancellationToken)
    {
        int succeeded;
        do
        {
            succeeded = 0;

            List<Guid> ids;
            await using (var scope = _scopeFactory.CreateAsyncScope())
                ids = await getIds(scope.ServiceProvider.GetRequiredService<IBudgetRepository>(), cancellationToken);

            foreach (var id in ids)
            {
                // A scope each, so one failure doesn't affect the others
                await using var scope = _scopeFactory.CreateAsyncScope();
                try
                {
                    await process(scope.ServiceProvider, id, cancellationToken);
                    succeeded++;
                }
                catch (DbUpdateConcurrencyException)
                {
                    _logger.LogInformation("Budget {BudgetId} was changed by someone else, will check again", id);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Maintenance failed for budget {BudgetId}, will try again", id);
                }
            }
        }
        while (succeeded > 0);
    }
}
