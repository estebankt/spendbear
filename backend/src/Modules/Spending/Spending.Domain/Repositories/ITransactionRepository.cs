using SpendBear.SharedKernel;
using Spending.Domain.Entities;

namespace Spending.Domain.Repositories;

/// <param name="Search">Part of the description, in any case.</param>
public sealed record TransactionFilter(
    Guid UserId,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    Guid? CategoryId = null,
    TransactionType? Type = null,
    string? Search = null);

/// <param name="Income">In the supported currency.</param>
/// <param name="Expense">In the supported currency.</param>
/// <param name="OtherCurrencies">How many of the transactions are left out of the sums.</param>
public sealed record TransactionTotals(int Count, decimal Income, decimal Expense, int OtherCurrencies);

public interface ITransactionRepository : IRepository<Transaction>
{
    Task<List<Transaction>> GetPageAsync(
        TransactionFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Every matching transaction, newest first.</summary>
    Task<List<Transaction>> GetAllAsync(TransactionFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Count and sums of every matching transaction, not only of one page.</summary>
    Task<TransactionTotals> GetTotalsAsync(TransactionFilter filter, CancellationToken cancellationToken = default);

    /// <summary>To change them: these are tracked, unlike the lists above.</summary>
    Task<List<Transaction>> GetByCategoryAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default);

    Task<bool> ImportExistsAsync(Guid importId, CancellationToken cancellationToken = default);
}
