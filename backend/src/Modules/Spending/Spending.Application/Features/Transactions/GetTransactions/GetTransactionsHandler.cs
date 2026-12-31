using SpendBear.SharedKernel;
using Spending.Domain.Repositories;
using Spending.Application.Features.Transactions.CreateTransaction;

namespace Spending.Application.Features.Transactions.GetTransactions;

public sealed class GetTransactionsHandler
{
    private readonly ITransactionRepository _transactionRepository;

    public GetTransactionsHandler(ITransactionRepository transactionRepository)
    {
        _transactionRepository = transactionRepository;
    }

    public async Task<Result<TransactionPage>> Handle(
        GetTransactionsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var filter = new TransactionFilter(userId, query.StartDate, query.EndDate, query.CategoryId, query.Type, query.Search);
        var transactions = await _transactionRepository.GetPageAsync(filter, query.PageNumber, query.PageSize, cancellationToken);
        var totals = await _transactionRepository.GetTotalsAsync(filter, cancellationToken);

        var dtos = transactions.Select(t => new TransactionDto(
            t.Id,
            t.Amount.Amount,
            t.Amount.Currency,
            t.Date,
            t.Description,
            t.CategoryId,
            t.Type
        )).ToList();

        return Result.Success(new TransactionPage(dtos, totals, query.PageNumber, query.PageSize));
    }
}
