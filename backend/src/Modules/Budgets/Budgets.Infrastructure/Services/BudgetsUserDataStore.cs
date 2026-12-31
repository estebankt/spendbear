using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;
using Budgets.Infrastructure.Persistence;

namespace Budgets.Infrastructure.Services;

public sealed class BudgetsUserDataStore : IUserDataStore
{
    private readonly BudgetsDbContext _context;

    public BudgetsUserDataStore(BudgetsDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyDictionary<string, object>> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        var budgets = await _context.Budgets.AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderBy(b => b.StartDate)
            .ToListAsync(cancellationToken);

        return new Dictionary<string, object>
        {
            ["budgets"] = budgets.Select(b => new
            {
                b.Id, b.Name, b.Amount, b.Currency, b.Period, b.StartDate, b.EndDate,
                b.CategoryId, b.CurrentSpent, b.AlertLevels, b.IsPaused
            }).ToList()
        };
    }

    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _context.Budgets.Where(b => b.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }
}
