namespace SpendBear.SharedKernel;

/// <summary>One category's income or expenses in one month. Month is its first day.</summary>
public record MonthlyCategoryTotal(DateOnly Month, Guid CategoryId, bool IsIncome, decimal Total);

public interface ITransactionReadService
{
    /// <summary>The user's totals per month and category. A null month means all months.</summary>
    Task<List<MonthlyCategoryTotal>> GetMonthlyTotalsAsync(
        Guid userId,
        DateOnly? month,
        CancellationToken cancellationToken);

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
