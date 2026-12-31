using SpendBear.SharedKernel;
using StatementImport.Application.DTOs;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Enums;

namespace StatementImport.Application.Services;

/// <summary>Compares a parsed statement with the ledger, for the customer's review.</summary>
public sealed class StatementReview
{
    private readonly ITransactionReadService _transactions;

    public StatementReview(ITransactionReadService transactions)
    {
        _transactions = transactions;
    }

    public async Task<Dictionary<Guid, LedgerEntry>> FindDuplicatesAsync(
        Guid userId,
        IReadOnlyCollection<ParsedTransaction> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
            return [];

        var ledger = await _transactions.GetEntriesAsync(
            userId,
            DateOnly.FromDateTime(rows.Min(r => r.Date)).AddDays(-DuplicateFinder.DaysApart),
            DateOnly.FromDateTime(rows.Max(r => r.Date)).AddDays(DuplicateFinder.DaysApart),
            cancellationToken);

        return DuplicateFinder.Find(rows, ledger);
    }

    public async Task<StatementUploadDto> ToDtoAsync(StatementUpload upload, CancellationToken cancellationToken)
    {
        // After confirming, every row would match its own transaction
        var duplicates = upload.Status == ImportStatus.PendingReview
            ? await FindDuplicatesAsync(upload.UserId, upload.ParsedTransactions, cancellationToken)
            : [];

        return new StatementUploadDto(
            upload.Id,
            upload.OriginalFileName,
            upload.UploadedAt,
            upload.Status,
            upload.ErrorMessage,
            upload.CanRetry,
            upload.LeftOutRows,
            upload.ParsedTransactions
                .OrderBy(t => t.Date).ThenBy(t => t.Description).ThenBy(t => t.Id)
                .Select(t => new ParsedTransactionDto(
                    t.Id,
                    t.Date,
                    t.Description,
                    t.Amount,
                    t.Currency,
                    t.SuggestedCategoryId,
                    t.ConfirmedCategoryId,
                    t.EffectiveCategoryId,
                    t.OriginalText,
                    t.IsIncluded,
                    t.NeedsCheck,
                    duplicates.TryGetValue(t.Id, out var entry)
                        ? new PossibleDuplicateDto(entry.Date, entry.Description)
                        : null))
                .ToList());
    }
}
