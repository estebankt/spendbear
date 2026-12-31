using SpendBear.SharedKernel;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Enums;

namespace StatementImport.Domain.Repositories;

public sealed record StatementUploadSummary(Guid Id, string OriginalFileName, DateTime UploadedAt, ImportStatus Status, int TransactionCount);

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

    /// <summary>For rows of the customer's imports whose category was deleted.</summary>
    Task ReplaceCategoryAsync(Guid userId, Guid oldCategoryId, Guid newCategoryId, CancellationToken cancellationToken = default);

    /// <summary>The customer's imports, newest first, without their rows.</summary>
    Task<List<StatementUploadSummary>> GetSummariesAsync(Guid userId, CancellationToken cancellationToken = default);
}
