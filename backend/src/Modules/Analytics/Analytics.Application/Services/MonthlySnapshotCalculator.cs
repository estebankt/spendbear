using Analytics.Domain.Entities;
using Analytics.Domain.Enums;
using Analytics.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Analytics.Application.Services;

/// <summary>
/// Works out monthly totals from the transactions. The caller saves.
/// </summary>
/// <remarks>
/// Snapshots are loaded before the transactions are read. If another server saves newer totals
/// in between, our save fails and is tried again.
/// </remarks>
public sealed class MonthlySnapshotCalculator
{
    private readonly IAnalyticSnapshotRepository _snapshots;
    private readonly ITransactionReadService _transactions;
    private readonly TimeProvider _timeProvider;

    public MonthlySnapshotCalculator(
        IAnalyticSnapshotRepository snapshots,
        ITransactionReadService transactions,
        TimeProvider timeProvider)
    {
        _snapshots = snapshots;
        _transactions = transactions;
        _timeProvider = timeProvider;
    }

    public async Task RecalculateMonthAsync(Guid userId, DateOnly month, CancellationToken cancellationToken)
    {
        var snapshot = await _snapshots.GetByUserIdAndDateAsync(userId, month, SnapshotPeriod.Monthly, cancellationToken);
        var totals = await _transactions.GetMonthlyTotalsAsync(userId, month, cancellationToken);

        await ApplyAsync(userId, month, snapshot, totals, cancellationToken);
    }

    /// <returns>The number of months.</returns>
    public async Task<int> RecalculateAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        var snapshots = (await _snapshots.GetSnapshotsByUserIdAsync(
                userId, period: SnapshotPeriod.Monthly, cancellationToken: cancellationToken))
            .ToDictionary(s => s.SnapshotDate);
        var totals = (await _transactions.GetMonthlyTotalsAsync(userId, null, cancellationToken))
            .ToLookup(t => t.Month);

        // Includes months whose transactions are all gone: their totals become zero
        var months = snapshots.Keys.Union(totals.Select(t => t.Key)).ToList();

        foreach (var month in months)
            await ApplyAsync(userId, month, snapshots.GetValueOrDefault(month), totals[month].ToList(), cancellationToken);

        return months.Count;
    }

    private async Task ApplyAsync(
        Guid userId,
        DateOnly month,
        AnalyticSnapshot? snapshot,
        List<MonthlyCategoryTotal> totals,
        CancellationToken cancellationToken)
    {
        if (snapshot is null)
        {
            if (totals.Count == 0)
                return;

            var created = AnalyticSnapshot.Create(userId, month, SnapshotPeriod.Monthly, 0, 0, [], []);
            if (created.IsFailure)
                throw new InvalidOperationException(created.Error.Message);

            snapshot = created.Value;
            await _snapshots.AddAsync(snapshot, cancellationToken);
        }

        snapshot.Recalculate(
            totals.Where(t => !t.IsIncome).ToDictionary(t => t.CategoryId, t => t.Total),
            totals.Where(t => t.IsIncome).ToDictionary(t => t.CategoryId, t => t.Total),
            _timeProvider.GetUtcNow().UtcDateTime);
    }
}
