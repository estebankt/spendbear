using Spending.Domain.Entities;

namespace Spending.Application.Features.Transactions.CreateTransaction;

public sealed record TransactionDto(
    Guid Id,
    decimal Amount,
    string Currency,
    DateTime Date,
    string Description,
    Guid CategoryId,
    TransactionType Type,
    string? Notes
)
{
    public static TransactionDto FromEntity(Transaction t) => new(
        t.Id, t.Amount.Amount, t.Amount.Currency, t.Date, t.Description, t.CategoryId, t.Type, t.Notes);
}
