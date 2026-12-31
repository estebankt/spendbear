using Budgets.Domain.Entities;
using Budgets.Domain.Repositories;

namespace Budgets.Application.Services;

/// <summary>
/// Adds the periods between a budget that starts in the past and today, so the customer sees
/// the current one at once. Does not save.
/// </summary>
public sealed class BudgetRenewer
{
    // Almost three years of a daily budget. The maintenance service adds what is left.
    private const int MaxPeriods = 1000;

    // Two months of a daily budget, the ones the customer is likely to look at
    private const int PeriodsToCalculate = 62;

    private readonly IBudgetRepository _budgetRepository;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly TimeProvider _timeProvider;

    public BudgetRenewer(
        IBudgetRepository budgetRepository,
        BudgetSpendingCalculator calculator,
        TimeProvider timeProvider)
    {
        _budgetRepository = budgetRepository;
        _calculator = calculator;
        _timeProvider = timeProvider;
    }

    public async Task RenewUpToTodayAsync(Budget budget, CancellationToken cancellationToken = default)
    {
        var cutoff = Budget.RenewalCutoff(_timeProvider.GetUtcNow().UtcDateTime);
        var added = new List<Budget>();

        for (var latest = budget; latest.EndDate < cutoff && added.Count < MaxPeriods; latest = added[^1])
        {
            var renewal = latest.Renew();
            if (renewal.IsFailure)
                break; // It has a next period already
            added.Add(renewal.Value);
        }

        // The spending of older periods follows from their BudgetCreatedEvent
        foreach (var period in added.TakeLast(PeriodsToCalculate))
            await _calculator.RecalculateAsync(period, cancellationToken);

        foreach (var period in added)
            await _budgetRepository.AddAsync(period, cancellationToken);
    }
}
