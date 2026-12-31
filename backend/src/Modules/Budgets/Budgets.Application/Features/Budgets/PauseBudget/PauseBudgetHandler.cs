using Budgets.Application.Abstractions;
using Budgets.Application.Features.Budgets.DTOs;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.PauseBudget;

public sealed class PauseBudgetHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly IBudgetsUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public PauseBudgetHandler(IBudgetRepository budgetRepository, IBudgetsUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _budgetRepository = budgetRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public Task<Result<BudgetDto>> Handle(Guid id, bool isPaused, Guid userId, CancellationToken cancellationToken = default)
        => _unitOfWork.RetryOnConflictAsync(async () =>
        {
            var budget = await _budgetRepository.GetByIdAsync(id, cancellationToken);
            if (budget is null || budget.UserId != userId)
                return Result.Failure<BudgetDto>(new Error("Budget.NotFound", "Budget not found"));

            // The next period may exist already
            budget.SetPaused(isPaused);
            foreach (var later in await _budgetRepository.GetLaterPeriodsAsync(budget, cancellationToken))
                later.SetPaused(isPaused);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success(BudgetDto.FromEntity(budget, _timeProvider.GetUtcNow().UtcDateTime));
        });
}
