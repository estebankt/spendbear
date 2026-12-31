using SpendBear.SharedKernel;
using StatementImport.Domain.Entities;

namespace StatementImport.Domain.Repositories;

public interface IStatementUploadRepository : IRepository<StatementUpload>
{
    Task<StatementUpload?> GetByIdWithTransactionsAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>
    /// Picks a statement that is due for parsing, counts the attempt, and keeps other servers off it
    /// for the given time. Null when there is nothing to do.
    /// </summary>
    Task<Guid?> ClaimNextForParsingAsync(DateTime now, TimeSpan reserveFor, CancellationToken cancellationToken = default);

    /// <summary>Deletes the text of statements that failed before the given moment.</summary>
    Task<int> DeleteTextOfFailedAsync(DateTime uploadedBefore, CancellationToken cancellationToken = default);

    Task<List<StatementUpload>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
