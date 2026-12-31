namespace SpendBear.SharedKernel;

public record TransactionReadModel(
    Guid TransactionId,
    Guid UserId,
    decimal Amount,
    string Currency,
    int Type,
    Guid CategoryId,
    DateTime Date);

public interface ITransactionReadService
{
    IAsyncEnumerable<TransactionReadModel> GetAllTransactionsAsync(Guid userId, CancellationToken cancellationToken);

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
