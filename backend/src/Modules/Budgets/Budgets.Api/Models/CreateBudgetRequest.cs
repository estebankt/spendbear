using Budgets.Domain.Enums;

namespace Budgets.Api.Models;

public sealed record CreateBudgetRequest(
    string Name,
    decimal Amount,
    string Currency,
    BudgetPeriod Period,
    DateTime? StartDate = null,
    Guid? CategoryId = null,
    decimal WarningThreshold = 80,
    decimal[]? AlertLevels = null // Several levels, such as [50, 75, 90]. Then WarningThreshold is ignored
);
