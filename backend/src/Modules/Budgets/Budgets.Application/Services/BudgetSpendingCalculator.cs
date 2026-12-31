using Budgets.Domain.Entities;
using SpendBear.SharedKernel;

namespace Budgets.Application.Services;

/// <summary>
/// Works out what was spent against a budget from the transactions themselves. A repeated
/// or out-of-order event then gives the same answer, which adding amounts up would not.
/// </summary>
public sealed class BudgetSpendingCalculator
{
    private readonly ITransactionReadService _transactions;
    private readonly TimeProvider _timeProvider;

    public BudgetSpendingCalculator(ITransactionReadService transactions, TimeProvider timeProvider)
    {
        _transactions = transactions;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Load the budget before calling this. If another process changes it in the meantime,
    /// saving fails and is retried, so an older total can't overwrite a newer one.
    /// </summary>
    public async Task RecalculateAsync(Budget budget, CancellationToken cancellationToken = default)
    {
        var total = await _transactions.GetExpenseTotalAsync(
            budget.UserId,
            budget.Currency,
            budget.CategoryId,
            budget.StartDate,
            budget.EndDate,
            cancellationToken);

        budget.UpdateSpent(total, _timeProvider.GetUtcNow().UtcDateTime);
    }
}
