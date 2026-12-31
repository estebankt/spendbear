using StatementImport.Domain.Enums;

namespace StatementImport.Application.DTOs;

public sealed record StatementUploadDto(
    Guid Id,
    string OriginalFileName,
    DateTime UploadedAt,
    ImportStatus Status,
    string? ErrorMessage,
    bool CanRetry,
    int LeftOutRows,
    List<ParsedTransactionDto> ParsedTransactions,
    ParsingProgressDto? Progress = null
);

/// <summary>How far the AI is. Only while the status is Parsing.</summary>
/// <param name="TransactionsFound">Before leaving out totals and unusable rows.</param>
/// <param name="Percent">An estimate: how far into the statement the latest transaction is.</param>
public sealed record ParsingProgressDto(int TransactionsFound, int Percent);

public sealed record ParsedTransactionDto(
    Guid Id,
    DateTime Date,
    string Description,
    decimal Amount,
    string Currency,
    Guid SuggestedCategoryId,
    Guid? ConfirmedCategoryId,
    Guid EffectiveCategoryId,
    string? OriginalText,
    bool IsIncluded,
    bool NeedsCheck,
    PossibleDuplicateDto? PossibleDuplicate
);

/// <summary>The transaction in the ledger that a row looks like.</summary>
public sealed record PossibleDuplicateDto(DateOnly Date, string Description);

public sealed record StatementUploadSummaryDto(
    Guid Id,
    string OriginalFileName,
    DateTime UploadedAt,
    ImportStatus Status,
    int TransactionCount
);
