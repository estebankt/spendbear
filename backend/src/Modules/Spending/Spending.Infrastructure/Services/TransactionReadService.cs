using Microsoft.EntityFrameworkCore;
using Spending.Infrastructure.Data;
using SpendBear.SharedKernel;

namespace Spending.Infrastructure.Services;

public sealed class TransactionReadService : ITransactionReadService
{
    private readonly SpendingDbContext _dbContext;

    public TransactionReadService(SpendingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<LedgerEntry>> GetEntriesAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var transactions = await _dbContext.Set<Spending.Domain.Entities.Transaction>()
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.Date >= start && t.Date < end)
            .ToListAsync(cancellationToken);

        return transactions
            .Select(t => new LedgerEntry(
                t.Id,
                DateOnly.FromDateTime(t.Date),
                t.Description,
                t.Amount.Amount,
                t.Amount.Currency,
                t.Type == Spending.Domain.Entities.TransactionType.Income,
                t.ImportId is not null))
            .ToList();
    }

    public async Task<List<MonthlyCategoryTotal>> GetMonthlyTotalsAsync(
        Guid userId,
        DateOnly? month,
        CancellationToken cancellationToken)
    {
        var transactions = _dbContext.Set<Spending.Domain.Entities.Transaction>()
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.Amount.Currency.ToUpper() == Currencies.Supported);

        if (month.HasValue)
        {
            var from = month.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var to = from.AddMonths(1);
            transactions = transactions.Where(t => t.Date >= from && t.Date < to);
        }

        var totals = await transactions
            .GroupBy(t => new { t.Date.Year, t.Date.Month, t.CategoryId, t.Type })
            .Select(g => new { g.Key, Total = g.Sum(t => t.Amount.Amount) })
            .ToListAsync(cancellationToken);

        return totals
            .Select(t => new MonthlyCategoryTotal(
                new DateOnly(t.Key.Year, t.Key.Month, 1),
                t.Key.CategoryId,
                t.Key.Type == Spending.Domain.Entities.TransactionType.Income,
                t.Total))
            .ToList();
    }

    public async Task<List<DailyCategoryTotal>> GetDailyTotalsAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var totals = await _dbContext.Set<Spending.Domain.Entities.Transaction>()
            .AsNoTracking()
            .Where(t => t.UserId == userId
                && t.Amount.Currency.ToUpper() == Currencies.Supported
                && t.Date >= start
                && t.Date < end)
            .GroupBy(t => new { t.Date.Year, t.Date.Month, t.Date.Day, t.CategoryId, t.Type })
            .Select(g => new { g.Key, Total = g.Sum(t => t.Amount.Amount) })
            .ToListAsync(cancellationToken);

        return totals
            .Select(t => new DailyCategoryTotal(
                new DateOnly(t.Key.Year, t.Key.Month, t.Key.Day),
                t.Key.CategoryId,
                t.Key.Type == Spending.Domain.Entities.TransactionType.Income,
                t.Total))
            .ToList();
    }

    public async Task<decimal> GetExpenseTotalAsync(
        Guid userId,
        string currency,
        Guid? categoryId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var transactions = _dbContext.Set<Spending.Domain.Entities.Transaction>()
            .AsNoTracking()
            .Where(t => t.UserId == userId
                && t.Type == Spending.Domain.Entities.TransactionType.Expense
                && t.Amount.Currency == currency
                && t.Date >= from
                && t.Date <= to);

        if (categoryId.HasValue)
            transactions = transactions.Where(t => t.CategoryId == categoryId.Value);

        return await transactions.SumAsync(t => t.Amount.Amount, cancellationToken);
    }

    public async Task<List<Guid>> GetAllUserIdsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Set<Spending.Domain.Entities.Transaction>()
            .AsNoTracking()
            .Select(t => t.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
