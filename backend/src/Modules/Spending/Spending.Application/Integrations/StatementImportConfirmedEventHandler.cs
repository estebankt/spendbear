using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;
using Spending.Application.Abstractions;
using Spending.Domain.Entities;
using Spending.Domain.Repositories;
using Spending.Domain.ValueObjects;
using StatementImport.Domain.Events;

namespace Spending.Application.Integrations;

public sealed class StatementImportConfirmedEventHandler : IEventHandler<StatementImportConfirmedEvent>
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ISpendingUnitOfWork _unitOfWork;
    private readonly ILogger<StatementImportConfirmedEventHandler> _logger;

    public StatementImportConfirmedEventHandler(
        ITransactionRepository transactionRepository,
        ISpendingUnitOfWork unitOfWork,
        ILogger<StatementImportConfirmedEventHandler> logger)
    {
        _transactionRepository = transactionRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Handle(StatementImportConfirmedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        // All rows are saved together, so if one is there the event was already handled
        if (await _transactionRepository.ImportExistsAsync(domainEvent.StatementUploadId, cancellationToken))
            return;

        var skipped = 0;

        for (var row = 0; row < domainEvent.Transactions.Count; row++)
        {
            var importData = domainEvent.Transactions[row];

            // In our system, positive amounts in statement are usually expenses
            // but let's be consistent with TransactionType.
            // Based on Spending module: Expense = 1, Income = 2.
            // If amount > 0, it's an expense. If amount < 0, it's income.
            var type = importData.Amount >= 0 ? TransactionType.Expense : TransactionType.Income;
            var absAmount = Math.Abs(importData.Amount);

            var moneyResult = Money.Create(absAmount, importData.Currency);
            if (moneyResult.IsFailure)
            {
                skipped++;
                continue;
            }

            var transactionResult = Transaction.CreateImported(
                domainEvent.StatementUploadId,
                row,
                moneyResult.Value,
                importData.Date,
                importData.Description,
                importData.CategoryId,
                domainEvent.UserId,
                type
            );

            if (transactionResult.IsSuccess)
            {
                await _transactionRepository.AddAsync(transactionResult.Value, cancellationToken);
            }
            else
            {
                skipped++;
            }
        }

        if (skipped > 0)
        {
            _logger.LogError("Import {ImportId}: {Skipped} of {Total} transactions were invalid and left out",
                domainEvent.StatementUploadId, skipped, domainEvent.Transactions.Count);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
