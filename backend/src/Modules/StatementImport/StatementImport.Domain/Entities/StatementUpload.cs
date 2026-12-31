using SpendBear.SharedKernel;
using StatementImport.Domain.Enums;
using StatementImport.Domain.Events;

namespace StatementImport.Domain.Entities;

public class StatementUpload : AggregateRoot
{
    public Guid UserId { get; private set; }
    public string OriginalFileName { get; private set; } = string.Empty;
    /// <summary>Only set on uploads from before PDFs stopped being kept.</summary>
    public string? StoredFilePath { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public ImportStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }

    /// <summary>The PDF's text. Only kept while it is needed: until parsing succeeds, or for a retry.</summary>
    public string? StatementText { get; private set; }

    /// <summary>How often the AI was asked since the upload or the last manual retry.</summary>
    public int ParseAttempts { get; private set; }

    /// <summary>
    /// No server starts parsing before this. While one is busy, it marks when the others may assume
    /// that it crashed.
    /// </summary>
    public DateTime? NextParseAt { get; private set; }

    /// <summary>Rows in the AI's answer that were unusable, so the customer can look for them.</summary>
    public int LeftOutRows { get; private set; }
    public int? StatementMonth { get; private set; }
    public int? StatementYear { get; private set; }

    private readonly List<ParsedTransaction> _parsedTransactions = new();
    public IReadOnlyCollection<ParsedTransaction> ParsedTransactions => _parsedTransactions.AsReadOnly();

    private StatementUpload() { }

    private StatementUpload(Guid userId, string originalFileName)
    {
        UserId = userId;
        OriginalFileName = originalFileName;
        UploadedAt = DateTime.UtcNow;
        Status = ImportStatus.Uploading;
    }

    public static Result<StatementUpload> Create(Guid userId, string originalFileName)
    {
        if (userId == Guid.Empty)
            return Result.Failure<StatementUpload>(new Error("StatementUpload.InvalidUser", "UserId is required."));

        if (string.IsNullOrWhiteSpace(originalFileName))
            return Result.Failure<StatementUpload>(new Error("StatementUpload.InvalidFileName", "File name is required."));

        if (!originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return Result.Failure<StatementUpload>(new Error("StatementUpload.InvalidFormat", "Only PDF files are accepted."));

        return Result.Success(new StatementUpload(userId, originalFileName));
    }

    public Result StartParsing(string statementText)
    {
        if (Status != ImportStatus.Uploading)
            return Result.Failure(new Error("StatementUpload.InvalidStatus", "Can only start parsing from Uploading status."));

        Status = ImportStatus.Parsing;
        StatementText = statementText.Replace("\0", ""); // PostgreSQL can't store this character
        return Result.Success();
    }

    public bool CanRetry => Status == ImportStatus.Failed && StatementText is not null;

    /// <summary>The customer asks to try a failed statement again.</summary>
    public Result Retry()
    {
        if (!CanRetry)
            return Result.Failure(new Error("StatementUpload.CannotRetry", "This statement can't be tried again. Upload it once more."));

        Status = ImportStatus.Parsing;
        ErrorMessage = null;
        ParseAttempts = 0;
        NextParseAt = null;
        return Result.Success();
    }

    /// <summary>Tries again on its own a bit later.</summary>
    public void PostponeParsing(DateTime until) => NextParseAt = until;

    public Result CompleteParsing(List<ParsedTransaction> transactions, int leftOutRows = 0)
    {
        if (Status != ImportStatus.Parsing)
            return Result.Failure(new Error("StatementUpload.InvalidStatus", "Can only complete parsing from Parsing status."));

        if (transactions.Count == 0)
            return Result.Failure(new Error("StatementUpload.NoTransactions", "No transactions were found in the statement."));

        _parsedTransactions.AddRange(transactions);
        LeftOutRows = leftOutRows;
        Status = ImportStatus.PendingReview;
        StatementText = null;
        NextParseAt = null;
        return Result.Success();
    }

    public Result MarkAsFailed(string errorMessage)
    {
        if (Status == ImportStatus.Confirmed || Status == ImportStatus.Cancelled)
            return Result.Failure(new Error("StatementUpload.InvalidStatus", "Cannot mark a confirmed or cancelled import as failed."));

        Status = ImportStatus.Failed;
        ErrorMessage = errorMessage;
        return Result.Success();
    }

    public Result EditTransaction(Guid parsedTransactionId, ParsedTransactionEdit edit)
    {
        if (Status != ImportStatus.PendingReview)
            return Result.Failure(new Error("StatementUpload.InvalidStatus", "Can only update transactions while in PendingReview status."));

        var transaction = _parsedTransactions.FirstOrDefault(t => t.Id == parsedTransactionId);
        if (transaction == null)
            return Result.Failure(new Error("StatementUpload.TransactionNotFound", "Parsed transaction not found."));

        return transaction.Edit(edit);
    }

    public Result Confirm()
    {
        if (Status != ImportStatus.PendingReview)
            return Result.Failure(new Error("StatementUpload.InvalidStatus", "Can only confirm an import that is in PendingReview status."));

        var included = _parsedTransactions.Where(t => t.IsIncluded).ToList();
        if (included.Count == 0)
            return Result.Failure(new Error("StatementUpload.NoTransactions", "Tick at least one transaction to import."));

        Status = ImportStatus.Confirmed;

        var confirmedTransactions = included.Select(t => new ConfirmedTransactionData(
            t.Date,
            t.Description,
            t.Amount,
            t.Currency,
            t.EffectiveCategoryId
        )).ToList();

        RaiseDomainEvent(new StatementImportConfirmedEvent(Id, UserId, confirmedTransactions));

        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status == ImportStatus.Confirmed)
            return Result.Failure(new Error("StatementUpload.InvalidStatus", "Cannot cancel a confirmed import."));

        Status = ImportStatus.Cancelled;
        StatementText = null;
        _parsedTransactions.Clear(); // Nobody can see them any more, so don't keep them
        return Result.Success();
    }
}
