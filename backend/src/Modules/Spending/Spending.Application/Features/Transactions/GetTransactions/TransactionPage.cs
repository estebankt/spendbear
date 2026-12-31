using SpendBear.SharedKernel;
using Spending.Application.Features.Transactions.CreateTransaction;
using Spending.Domain.Repositories;

namespace Spending.Application.Features.Transactions.GetTransactions;

/// <summary>One page of transactions, with the totals of all pages.</summary>
public sealed class TransactionPage : PagedResult<TransactionDto>
{
    public decimal TotalIncome { get; }
    public decimal TotalExpense { get; }

    /// <summary>Transactions in currencies that the totals leave out.</summary>
    public int OtherCurrencies { get; }

    public TransactionPage(List<TransactionDto> items, TransactionTotals totals, int pageNumber, int pageSize)
        : base(items, totals.Count, pageNumber, pageSize)
    {
        TotalIncome = totals.Income;
        TotalExpense = totals.Expense;
        OtherCurrencies = totals.OtherCurrencies;
    }
}
