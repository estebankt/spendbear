namespace SpendBear.SharedKernel;

/// <summary>One category's income or expenses in one month. Month is its first day.</summary>
public record MonthlyCategoryTotal(DateOnly Month, Guid CategoryId, bool IsIncome, decimal Total);

/// <summary>One category's income or expenses on one day.</summary>
public record DailyCategoryTotal(DateOnly Date, Guid CategoryId, bool IsIncome, decimal Total);

/// <summary>One transaction in the customer's ledger.</summary>
/// <param name="IsImported">It came from a statement, not entered by hand.</param>
public record LedgerEntry(
    Guid Id, DateOnly Date, string Description, decimal Amount, string Currency, bool IsIncome, bool IsImported = false);

public interface ITransactionReadService
{
    /// <summary>The user's transactions between two days, both included.</summary>
    Task<List<LedgerEntry>> GetEntriesAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>The user's totals per month and category. A null month means all months.</summary>
    Task<List<MonthlyCategoryTotal>> GetMonthlyTotalsAsync(
        Guid userId,
        DateOnly? month,
        CancellationToken cancellationToken);

    /// <summary>The user's totals per day and category between two days, both included.</summary>
    Task<List<DailyCategoryTotal>> GetDailyTotalsAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>
    /// Total of the user's expenses in one currency between two moments, both included.
    /// A null category means all categories.
    /// </summary>
    Task<decimal> GetExpenseTotalAsync(
        Guid userId,
        string currency,
        Guid? categoryId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken);

    Task<List<Guid>> GetAllUserIdsAsync(CancellationToken cancellationToken);
}
