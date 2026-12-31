using Budgets.Domain.Entities;
using SpendBear.SharedKernel;

namespace Budgets.Domain.Repositories;

public interface IBudgetRepository : IRepository<Budget>
{
    Task<List<Budget>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<Budget>> GetActiveBudgetsForUserAsync(Guid userId, DateTime date, CancellationToken cancellationToken = default);
    Task<List<Budget>> GetBudgetsByCategoryAsync(Guid userId, Guid categoryId, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>Periods that share at least a day with the range.</summary>
    Task<List<Budget>> GetBudgetsInRangeAsync(Guid userId, DateTime from, DateTime to, Guid? categoryId, CancellationToken cancellationToken = default);

    /// <summary>Periods of the same budget that start after the given one.</summary>
    Task<List<Budget>> GetLaterPeriodsAsync(Budget budget, CancellationToken cancellationToken = default);

    /// <summary>Budgets whose spending was never worked out from the transactions.</summary>
    Task<List<Guid>> GetIdsNeverCalculatedAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>Budgets that end before the cutoff and have no next period yet.</summary>
    Task<List<Guid>> GetIdsDueForRenewalAsync(DateTime cutoff, int limit, CancellationToken cancellationToken = default);
}
