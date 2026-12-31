using SpendBear.SharedKernel;

namespace Spending.Application.Features.Transactions.CreateTransaction;

public static class CreateTransactionValidator
{
    public static Result Validate(CreateTransactionCommand command)
    {
        if (command.Amount <= 0)
            return Result.Failure(new Error("CreateTransaction.InvalidAmount", "Amount must be greater than zero."));

        if (command.Amount > Amounts.Max)
            return Result.Failure(Amounts.TooLarge);

        if (string.IsNullOrWhiteSpace(command.Currency))
            return Result.Failure(new Error("CreateTransaction.InvalidCurrency", "Currency is required."));

        if (command.Currency != Currencies.Supported)
            return Result.Failure(Currencies.NotSupported);

        if (command.CategoryId == Guid.Empty)
            return Result.Failure(new Error("CreateTransaction.InvalidCategory", "Category ID is required."));

        if (command.Date > DateTime.UtcNow.AddDays(1))
            return Result.Failure(new Error("CreateTransaction.InvalidDate", "Transaction date cannot be in the future."));

        if (string.IsNullOrWhiteSpace(command.Description))
            return Result.Failure(new Error("CreateTransaction.InvalidDescription", "Description is required."));

        if (command.Description.Length > 500)
            return Result.Failure(new Error("CreateTransaction.InvalidDescription", "Description cannot exceed 500 characters."));

        if (command.Notes?.Length > 1000)
            return Result.Failure(new Error("CreateTransaction.InvalidNotes", "Notes cannot exceed 1000 characters."));

        return Result.Success();
    }
}
