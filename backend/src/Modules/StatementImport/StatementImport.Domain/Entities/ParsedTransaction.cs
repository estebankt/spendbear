using SpendBear.SharedKernel;

namespace StatementImport.Domain.Entities;

/// <summary>What the customer changed in one row. Null means unchanged.</summary>
public sealed record ParsedTransactionEdit(
    DateTime? Date = null,
    string? Description = null,
    decimal? Amount = null,
    Guid? CategoryId = null,
    bool? IsIncluded = null);

public class ParsedTransaction : Entity
{
    public const int MaxDescriptionLength = 500;
    public const decimal MaxAmount = 1_000_000m;

    public Guid StatementUploadId { get; private set; }
    public DateTime Date { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public Guid SuggestedCategoryId { get; private set; }
    public Guid? ConfirmedCategoryId { get; private set; }
    public string? OriginalText { get; private set; }

    /// <summary>Whether confirming the import adds this row to the ledger.</summary>
    public bool IsIncluded { get; private set; } = true;

    /// <summary>The amount isn't in the statement's text, so the AI may have got it wrong.</summary>
    public bool NeedsCheck { get; private set; }

    public Guid EffectiveCategoryId => ConfirmedCategoryId ?? SuggestedCategoryId;

    private ParsedTransaction() { }

    public ParsedTransaction(
        Guid statementUploadId,
        DateTime date,
        string description,
        decimal amount,
        string currency,
        Guid suggestedCategoryId,
        string? originalText,
        bool needsCheck = false)
    {
        StatementUploadId = statementUploadId;
        Date = date;
        Description = description;
        Amount = amount;
        Currency = currency;
        SuggestedCategoryId = suggestedCategoryId;
        OriginalText = originalText;
        NeedsCheck = needsCheck;
    }

    public void SetIncluded(bool isIncluded) => IsIncluded = isIncluded;

    /// <summary>Applies the customer's corrections. Null leaves a value as it is.</summary>
    public Result Edit(ParsedTransactionEdit edit)
    {
        var description = edit.Description?.Trim();
        if (description is { Length: 0 or > MaxDescriptionLength })
            return Result.Failure(new Error("ParsedTransaction.InvalidDescription", $"Each description needs 1 to {MaxDescriptionLength} characters."));

        var amount = edit.Amount is { } value ? Math.Round(value, 2) : (decimal?)null;
        if (amount is { } rounded && (rounded == 0 || Math.Abs(rounded) > MaxAmount))
            return Result.Failure(new Error("ParsedTransaction.InvalidAmount", "Each amount must be more or less than zero, and realistic."));

        if (edit.Date is { } date && !IsPlausibleDate(date, DateTime.UtcNow))
            return Result.Failure(new Error("ParsedTransaction.InvalidDate", "Each date must be in the last 10 years, and not in the future."));

        Description = description ?? Description;
        Amount = amount ?? Amount;
        Date = edit.Date is { } newDate ? DateTime.SpecifyKind(newDate.Date, DateTimeKind.Utc) : Date;
        ConfirmedCategoryId = edit.CategoryId ?? ConfirmedCategoryId;
        IsIncluded = edit.IsIncluded ?? IsIncluded;
        return Result.Success();
    }

    // A day of margin, because the customer's date can be ahead of UTC
    public static bool IsPlausibleDate(DateTime date, DateTime now)
        => date.Date <= now.Date.AddDays(1) && date.Date >= now.Date.AddYears(-10);
}
