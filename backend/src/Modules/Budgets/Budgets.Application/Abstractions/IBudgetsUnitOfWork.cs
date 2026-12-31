using SpendBear.SharedKernel;

namespace Budgets.Application.Abstractions;

public interface IBudgetsUnitOfWork : IUnitOfWork
{
    /// <summary>
    /// Runs the operation again from the start if someone else changed the same budget first,
    /// such as the background update of its spending. The operation must load what it changes.
    /// </summary>
    Task<T> RetryOnConflictAsync<T>(Func<Task<T>> operation);
}
