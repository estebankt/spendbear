using Budgets.Application.Abstractions;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.DeleteBudget;

public sealed class DeleteBudgetHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly IBudgetsUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public DeleteBudgetHandler(
        IBudgetRepository budgetRepository,
        IBudgetsUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _budgetRepository = budgetRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public Task<Result> Handle(
        DeleteBudgetCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
        => _unitOfWork.RetryOnConflictAsync(() => HandleOnceAsync(command, userId, cancellationToken));

    private async Task<Result> HandleOnceAsync(
        DeleteBudgetCommand command,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var budget = await _budgetRepository.GetByIdAsync(command.Id, cancellationToken);
        if (budget is null)
            return Result.Failure(new Error("Budget.NotFound", "Budget not found"));

        if (budget.UserId != userId)
            return Result.Failure(new Error("Budget.Unauthorized", "You can only delete your own budgets"));

        // Whichever period was chosen, the budget stops. Other periods that are over stay as history.
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var later in await _budgetRepository.GetLaterPeriodsAsync(budget, cancellationToken))
        {
            if (later.HasEnded(now))
                later.StopRenewing();
            else
                await _budgetRepository.DeleteAsync(later, cancellationToken);
        }

        await _budgetRepository.DeleteAsync(budget, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
