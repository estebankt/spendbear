using SpendBear.SharedKernel;
using Spending.Domain.Events;
using Spending.Domain.ValueObjects;

namespace Spending.Domain.Entities;

public class Transaction : AggregateRoot
{
    public Money Amount { get; private set; } = Money.Zero();
    public DateTime Date { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid CategoryId { get; private set; }

    /// <summary>The customer's own words. Null = none.</summary>
    public string? Notes { get; private set; }

    public Guid UserId { get; private set; }
    public TransactionType Type { get; private set; }

    /// <summary>The statement import this came from. Null = entered by hand.</summary>
    public Guid? ImportId { get; private set; }

    /// <summary>Position in that import. With ImportId it is unique, so an import can't be added twice.</summary>
    public int? ImportRow { get; private set; }

    private Transaction() { }

    private Transaction(Money amount, DateTime date, string description, Guid categoryId, Guid userId, TransactionType type, string? notes)
    {
        Amount = amount;
        Date = date;
        Description = description;
        CategoryId = categoryId;
        UserId = userId;
        Type = type;
        Notes = CleanNotes(notes);
    }

    public static Result<Transaction> Create(Money amount, DateTime date, string description, Guid categoryId, Guid userId, TransactionType type, string? notes = null)
    {
        if (amount == null)
            return Result.Failure<Transaction>(new Error("Transaction.InvalidAmount", "Amount is required"));

        if (userId == Guid.Empty)
            return Result.Failure<Transaction>(new Error("Transaction.InvalidUser", "UserId is required"));

        if (categoryId == Guid.Empty)
            return Result.Failure<Transaction>(new Error("Transaction.InvalidCategory", "CategoryId is required"));

        var transaction = new Transaction(amount, date, description, categoryId, userId, type, notes);

        // Raise domain event
        transaction.RaiseDomainEvent(new TransactionCreatedEvent(
            transaction.Id,
            userId,
            amount.Amount,
            amount.Currency,
            type,
            categoryId,
            date
        ));

        return Result.Success(transaction);
    }

    public static Result<Transaction> CreateImported(
        Guid importId, int importRow, Money amount, DateTime date, string description, Guid categoryId, Guid userId, TransactionType type)
    {
        var result = Create(amount, date, description, categoryId, userId, type);
        if (result.IsSuccess)
        {
            result.Value.ImportId = importId;
            result.Value.ImportRow = importRow;
        }

        return result;
    }

    public void Update(Money amount, DateTime date, string description, Guid categoryId, TransactionType type, string? notes)
    {
        // Capture old values before updating
        var oldAmount = Amount.Amount;
        var oldType = Type;
        var oldCategoryId = CategoryId;
        var oldDate = Date;

        // Update properties
        Amount = amount;
        Date = date;
        Description = description;
        CategoryId = categoryId;
        Type = type;
        Notes = CleanNotes(notes);

        // Raise domain event with old and new values
        RaiseDomainEvent(new TransactionUpdatedEvent(
            Id,
            UserId,
            amount.Amount,
            amount.Currency,
            type,
            categoryId,
            date,
            oldAmount,
            oldType,
            oldCategoryId,
            oldDate
        ));
    }

    public void MoveToCategory(Guid categoryId) => Update(Amount, Date, Description, categoryId, Type, Notes);

    private static string? CleanNotes(string? notes) => string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

    public void Delete()
    {
        // Raise domain event with current values for reversal
        RaiseDomainEvent(new TransactionDeletedEvent(
            Id,
            UserId,
            Amount.Amount,
            Amount.Currency,
            Type,
            CategoryId,
            Date
        ));
    }
}
