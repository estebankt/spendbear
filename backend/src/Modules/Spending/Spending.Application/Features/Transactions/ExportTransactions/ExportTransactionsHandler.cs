using System.Globalization;
using System.Text;
using Spending.Domain.Entities;
using Spending.Domain.Repositories;

namespace Spending.Application.Features.Transactions.ExportTransactions;

/// <summary>Writes transactions as CSV, for a spreadsheet.</summary>
public sealed class ExportTransactionsHandler
{
    private readonly ITransactionRepository _transactions;
    private readonly ICategoryRepository _categories;

    public ExportTransactionsHandler(ITransactionRepository transactions, ICategoryRepository categories)
    {
        _transactions = transactions;
        _categories = categories;
    }

    public async Task<string> Handle(TransactionFilter filter, CancellationToken cancellationToken = default)
    {
        var transactions = await _transactions.GetAllAsync(filter, cancellationToken);
        var categories = (await _categories.GetAllAvailableCategoriesForUserAsync(filter.UserId, cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);

        var csv = new StringBuilder("Date,Description,Category,Type,Amount,Currency,Notes\r\n");
        foreach (var transaction in transactions)
        {
            // Spending is negative, so a spreadsheet can add the column up
            var amount = transaction.Type == TransactionType.Income ? transaction.Amount.Amount : -transaction.Amount.Amount;
            csv.AppendJoin(',',
                    transaction.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Text(transaction.Description),
                    Text(categories.GetValueOrDefault(transaction.CategoryId, "Unknown")),
                    transaction.Type,
                    amount.ToString("0.00", CultureInfo.InvariantCulture),
                    Text(transaction.Amount.Currency),
                    Text(transaction.Notes ?? ""))
                .Append("\r\n");
        }
        return csv.ToString();
    }

    private static string Text(string value)
    {
        // Spreadsheets run text that starts like this as a formula. An imported statement could hold one
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;
        return value.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
