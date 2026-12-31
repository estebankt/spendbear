using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SpendBear.SharedKernel;
using StatementImport.Application;
using StatementImport.Application.Abstractions;
using StatementImport.Domain.Entities;

namespace StatementImport.Infrastructure.Services;

/// <summary>
/// Reads the AI's JSON one row at a time. An unusable row is left out and counted, without losing the others.
/// </summary>
public static partial class AiAnswerReader
{
    // Only dollars for now: adding up other currencies as if they were dollars would be wrong
    private const string Currency = "USD";
    private const int MaxOriginalTextLength = 2000;

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd", "yyyy/MM/dd", "MM/dd/yyyy", "M/d/yyyy", "MM-dd-yyyy", "dd/MM/yyyy", "d/M/yyyy",
        "MMMM d, yyyy", "MMMM dd, yyyy", "MMM d, yyyy", "MMM dd, yyyy"
    ];

    public static Result<ParsedStatement> Read(string json, string statementText, DateTime now)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            // Another attempt usually answers with valid JSON
            return Result.Failure<ParsedStatement>(StatementImportErrors.AiParsingFailed);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("transactions", out var rows)
                || rows.ValueKind != JsonValueKind.Array)
                return Result.Failure<ParsedStatement>(StatementImportErrors.AiParsingFailed);

            var transactions = new List<RawParsedTransaction>();
            var leftOut = 0;
            foreach (var row in rows.EnumerateArray())
            {
                if (ReadRow(row, statementText, now) is { } transaction)
                    transactions.Add(transaction);
                else
                    leftOut++;
            }

            return transactions.Count == 0
                ? Result.Failure<ParsedStatement>(StatementImportErrors.NoTransactionsParsed)
                : Result.Success(new ParsedStatement(transactions, leftOut));
        }
    }

    private static RawParsedTransaction? ReadRow(JsonElement row, string statementText, DateTime now)
    {
        if (row.ValueKind != JsonValueKind.Object)
            return null;

        var description = Text(row, "description")?.Trim();
        var currency = Text(row, "currency")?.Trim();
        if (string.IsNullOrEmpty(description)
            || !(string.IsNullOrEmpty(currency) || currency.Equals(Currency, StringComparison.OrdinalIgnoreCase))
            || !DateTime.TryParseExact(Text(row, "date")?.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || !ParsedTransaction.IsPlausibleDate(date, now)
            || Amount(row) is not { } exact)
            return null;

        var amount = Math.Round(exact, 2);
        if (amount == 0 || Math.Abs(amount) > ParsedTransaction.MaxAmount)
            return null;

        return new RawParsedTransaction(
            DateTime.SpecifyKind(date, DateTimeKind.Utc),
            Shorten(description, ParsedTransaction.MaxDescriptionLength),
            amount,
            Currency,
            Text(row, "suggestedCategoryName") ?? string.Empty,
            Text(row, "originalText") is { } original ? Shorten(original, MaxOriginalTextLength) : null,
            NeedsCheck: !Contains(statementText, Math.Abs(amount)));
    }

    private static string? Text(JsonElement row, string name)
        => row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!.Replace("\0", "") // PostgreSQL can't store this character
            : null;

    private static decimal? Amount(JsonElement row)
    {
        if (!row.TryGetProperty("amount", out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
            JsonValueKind.String when decimal.TryParse(
                WithDecimalPoint(value.GetString()!), NumberStyles.Number, CultureInfo.InvariantCulture, out var number) => number,
            _ => null
        };
    }

    /// <summary>Turns 1.234,50 into 1234.50. Read as it stands, 128,27 would become 12827.</summary>
    private static string WithDecimalPoint(string text)
    {
        text = text.Replace("$", "").Trim();
        return DecimalComma().IsMatch(text) ? text.Replace(".", "").Replace(" ", "").Replace(',', '.') : text;
    }

    [GeneratedRegex(@"^[+-]?\d[\d. ]*,\d{1,2}$")]
    private static partial Regex DecimalComma();

    /// <summary>
    /// Whether the statement shows this amount, as 1234.50 or 1,234.50, or as 50 for whole amounts.
    /// Many countries write 1234,50, 1.234,50 or 1 234,50 instead.
    /// </summary>
    private static bool Contains(string statementText, decimal amount)
    {
        string[] forms = [amount.ToString("0.00", CultureInfo.InvariantCulture), amount.ToString("#,##0.00", CultureInfo.InvariantCulture)];
        if (amount < 1)
            forms = [.. forms, amount.ToString(".00", CultureInfo.InvariantCulture)];
        if (amount == Math.Truncate(amount))
            forms = [.. forms, amount.ToString("0", CultureInfo.InvariantCulture), amount.ToString("#,##0", CultureInfo.InvariantCulture)];
        if (forms.Any(form => statementText.Contains(form, StringComparison.Ordinal)))
            return true;

        // Not followed by a digit: 4,50 is not in 4,500.00
        var whole = Math.Truncate(amount);
        var cents = ((int)((amount - whole) * 100)).ToString("00", CultureInfo.InvariantCulture);
        var grouped = whole.ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", @"[.\s]?");
        return Regex.IsMatch(statementText, $@"{grouped},{cents}(?!\d)");
    }

    private static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];
}
