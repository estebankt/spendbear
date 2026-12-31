using StatementImport.Application.Abstractions;

namespace StatementImport.Application.Services;

/// <summary>Recognizes totals, balances, payments and interest that the AI took for transactions.</summary>
internal static class SummaryRows
{
    private static readonly string[] SummaryKeywords =
    [
        "total purchases",
        "total this period",
        "total fees",
        "total taxes",
        "total interest",
        "total charges",
        "subtotal",
        "sub-total",
        "previous balance",
        "new balance",
        "closing balance",
        "opening balance",
        "beginning balance",
        "ending balance",
        "statement balance",
        "minimum payment",
        "minimum due",
        "payment due",
        "amount due",
        "finance charge",
        "interest charge",
        "interest charged",
        "purchase interest",
        "credit limit",
        "available credit",
        "cash advance limit",
        "year-to-date",
        "year to date",
        "ytd totals",
        "ytd interest",
        "ytd fees",
        "promotional balance",
        "deferred interest",
        "account number",
        "statement date",
        "payment received",
        "payment - thank you",
        "autopay payment",
        "total credits",
        "total debits",
        "total payments",
        "rewards summary",
        "points earned",
        "cashback earned"
    ];

    internal static bool IsSummaryRow(RawParsedTransaction transaction)
    {
        var description = transaction.Description;
        var originalText = transaction.OriginalText;

        return ContainsSummaryKeyword(description) || ContainsSummaryKeyword(originalText);
    }

    private static bool ContainsSummaryKeyword(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var normalized = text.Trim();
        foreach (var keyword in SummaryKeywords)
        {
            if (normalized.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
