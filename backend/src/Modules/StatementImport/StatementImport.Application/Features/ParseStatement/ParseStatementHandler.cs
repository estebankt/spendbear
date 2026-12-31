using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Application.Services;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Enums;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Features.ParseStatement;

/// <summary>Turns a queued statement into rows for the customer to review. Runs in the background.</summary>
public sealed class ParseStatementHandler
{
    public const int MaxAttempts = 3;
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(1);

    private readonly IStatementUploadRepository _repository;
    private readonly IStatementImportUnitOfWork _unitOfWork;
    private readonly IStatementParsingService _parsingService;
    private readonly ICategoryProvider _categoryProvider;
    private readonly StatementReview _review;
    private readonly IParsingProgressStore _progress;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ParseStatementHandler> _logger;

    public ParseStatementHandler(
        IStatementUploadRepository repository,
        IStatementImportUnitOfWork unitOfWork,
        IStatementParsingService parsingService,
        ICategoryProvider categoryProvider,
        StatementReview review,
        IParsingProgressStore progress,
        TimeProvider timeProvider,
        ILogger<ParseStatementHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _parsingService = parsingService;
        _categoryProvider = categoryProvider;
        _review = review;
        _progress = progress;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task Handle(Guid uploadId, CancellationToken cancellationToken)
    {
        var upload = await _repository.GetByIdWithTransactionsAsync(uploadId, cancellationToken);
        if (upload is not { Status: ImportStatus.Parsing, StatementText: not null })
            return; // Cancelled or deleted since

        // The attempts are counted before they start, so a statement that crashes the server ends here
        if (upload.ParseAttempts > MaxAttempts)
        {
            await FailAsync(upload, StatementImportErrors.AiParsingFailed, cancellationToken);
            return;
        }

        var categories = await _categoryProvider.GetAvailableCategoriesForUserAsync(upload.UserId, cancellationToken);

        // Also clears what an earlier attempt got to
        await SaveProgressAsync(uploadId, new ParsingProgress(0, 0), cancellationToken);
        var savedAt = _timeProvider.GetTimestamp();
        var parsed = await _parsingService.ParseStatementTextAsync(upload.StatementText, categories, async progress =>
        {
            if (_timeProvider.GetElapsedTime(savedAt) < ProgressInterval)
                return;
            await SaveProgressAsync(uploadId, progress, cancellationToken);
            savedAt = _timeProvider.GetTimestamp();
        }, cancellationToken);
        if (parsed.IsFailure)
        {
            if (parsed.Error == StatementImportErrors.AiParsingFailed && upload.ParseAttempts < MaxAttempts)
            {
                upload.PostponeParsing(_timeProvider.GetUtcNow().UtcDateTime.AddSeconds(5 * Math.Pow(3, upload.ParseAttempts - 1)));
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }

            await FailAsync(upload, parsed.Error, cancellationToken);
            return;
        }

        var rows = new List<ParsedTransaction>();
        var fallback = categories.FirstOrDefault(c => c.Name.Equals("Miscellaneous", StringComparison.OrdinalIgnoreCase))
            ?? categories.FirstOrDefault();
        foreach (var raw in parsed.Value.Transactions.Where(t => !SummaryRows.IsSummaryRow(t)))
        {
            var categoryId = await _categoryProvider.GetCategoryIdByNameAsync(raw.SuggestedCategoryName, upload.UserId, cancellationToken);
            rows.Add(new ParsedTransaction(
                upload.Id,
                raw.Date,
                raw.Description,
                raw.Amount,
                raw.Currency,
                categoryId ?? fallback?.Id ?? Guid.Empty,
                raw.OriginalText,
                raw.NeedsCheck));
        }

        if (rows.Count == 0)
        {
            await FailAsync(upload, StatementImportErrors.NoTransactionsParsed, cancellationToken);
            return;
        }

        var duplicates = await _review.FindDuplicatesAsync(upload.UserId, rows, cancellationToken);
        foreach (var row in rows)
        {
            if (duplicates.TryGetValue(row.Id, out var entry) && DuplicateFinder.IsCertain(row, entry))
                row.SetIncluded(false);
        }

        upload.CompleteParsing(rows, parsed.Value.LeftOutRows);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveProgressAsync(Guid uploadId, ParsingProgress progress, CancellationToken cancellationToken)
    {
        try
        {
            await _progress.SaveAsync(uploadId, progress, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Only the progress bar depends on it
            _logger.LogWarning(ex, "The progress of statement {UploadId} could not be saved", uploadId);
        }
    }

    private async Task FailAsync(StatementUpload upload, Error error, CancellationToken cancellationToken)
    {
        _logger.LogWarning("Statement {UploadId} failed: {Code}", upload.Id, error.Code);
        upload.MarkAsFailed(error.Message);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
