using SpendBear.SharedKernel;
using Spending.Application.Abstractions;
using Spending.Domain.Entities;
using Spending.Domain.Repositories;
using Spending.Domain.ValueObjects;

namespace Spending.Application.Features.Transactions.CreateTransaction;

public sealed class CreateTransactionHandler
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryAccessService _categoryAccess;
    private readonly ISpendingUnitOfWork _unitOfWork;

    public CreateTransactionHandler(
        ITransactionRepository transactionRepository,
        ICategoryAccessService categoryAccess,
        ISpendingUnitOfWork unitOfWork)
    {
        _transactionRepository = transactionRepository;
        _categoryAccess = categoryAccess;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<TransactionDto>> Handle(
        CreateTransactionCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // Create Money value object
        var moneyResult = Money.Create(command.Amount, command.Currency);
        if (moneyResult.IsFailure)
            return Result.Failure<TransactionDto>(moneyResult.Error);

        // Create Transaction aggregate
        var transactionResult = Transaction.Create(
            moneyResult.Value,
            command.Date,
            command.Description,
            command.CategoryId,
            userId,
            command.Type,
            command.Notes
        );

        if (transactionResult.IsFailure)
            return Result.Failure<TransactionDto>(transactionResult.Error);

        if (!await _categoryAccess.CanUseAsync(userId, command.CategoryId, cancellationToken))
            return Result.Failure<TransactionDto>(CategoryErrors.NotAvailable);

        // Add to repository
        await _transactionRepository.AddAsync(transactionResult.Value, cancellationToken);

        // Save changes
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(TransactionDto.FromEntity(transactionResult.Value));
    }
}
