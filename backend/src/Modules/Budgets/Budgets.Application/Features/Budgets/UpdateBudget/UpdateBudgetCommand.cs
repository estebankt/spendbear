using Budgets.Domain.Enums;

namespace Budgets.Application.Features.Budgets.UpdateBudget;

public sealed record UpdateBudgetCommand(
    Guid Id,
    string Name,
    decimal Amount,
    BudgetPeriod Period,
    DateTime? StartDate, // Null = keep the current one
    Guid? CategoryId,
    decimal WarningThreshold,
    IReadOnlyCollection<decimal>? AlertLevels = null // Null = only the warning threshold
);
