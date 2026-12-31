using Budgets.Application.Features.Budgets.DTOs;
using Budgets.Domain.Entities;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.GetBudgets;

public sealed class GetBudgetsHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly TimeProvider _timeProvider;

    public GetBudgetsHandler(IBudgetRepository budgetRepository, TimeProvider timeProvider)
    {
        _budgetRepository = budgetRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Result<List<BudgetDto>>> Handle(
        GetBudgetsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        List<Budget> budgets;

        if (query.ActiveOnly)
        {
            var date = query.Date ?? _timeProvider.GetUtcNow().UtcDateTime;

            if (query.CategoryId.HasValue)
            {
                budgets = await _budgetRepository.GetBudgetsByCategoryAsync(
                    userId,
                    query.CategoryId.Value,
                    date,
                    cancellationToken);
            }
            else
            {
                budgets = await _budgetRepository.GetActiveBudgetsForUserAsync(
                    userId,
                    date,
                    cancellationToken);
            }
        }
        else
        {
            budgets = await _budgetRepository.GetByUserIdAsync(userId, cancellationToken);
        }

        var dtos = budgets.Select(BudgetDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
