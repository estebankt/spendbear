using SpendBear.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Spending.Domain.Entities;
using Spending.Domain.Repositories;
using SpendBear.Infrastructure.Core.Data;

namespace Spending.Infrastructure.Data.Repositories;

public class TransactionRepository : BaseRepository<Transaction>, ITransactionRepository
{
    private readonly SpendingDbContext _context;

    public TransactionRepository(SpendingDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<List<Transaction>> GetPageAsync(
        TransactionFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return Matching(filter)
            .OrderByDescending(t => t.Date)
            .ThenBy(t => t.Id) // Without a fixed order, rows can repeat or go missing between pages
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Transaction>> GetAllAsync(TransactionFilter filter, CancellationToken cancellationToken = default)
        => Matching(filter).OrderByDescending(t => t.Date).ThenBy(t => t.Id).ToListAsync(cancellationToken);

    public async Task<TransactionTotals> GetTotalsAsync(TransactionFilter filter, CancellationToken cancellationToken = default)
    {
        var groups = await Matching(filter)
            .GroupBy(t => new { t.Type, IsSupported = t.Amount.Currency.ToUpper() == Currencies.Supported })
            .Select(g => new { g.Key.Type, g.Key.IsSupported, Count = g.Count(), Sum = g.Sum(t => t.Amount.Amount) })
            .ToListAsync(cancellationToken);

        return new TransactionTotals(
            groups.Sum(g => g.Count),
            groups.Where(g => g.IsSupported && g.Type == TransactionType.Income).Sum(g => g.Sum),
            groups.Where(g => g.IsSupported && g.Type == TransactionType.Expense).Sum(g => g.Sum),
            groups.Where(g => !g.IsSupported).Sum(g => g.Count));
    }

    private IQueryable<Transaction> Matching(TransactionFilter filter)
    {
        var query = _context.Set<Transaction>()
            .AsNoTracking()
            .Where(t => t.UserId == filter.UserId);

        if (filter.StartDate.HasValue)
        {
            // A date without a time zone, such as 2026-12-01, is a calendar date like the stored ones
            var from = DateTime.SpecifyKind(filter.StartDate.Value, DateTimeKind.Utc);
            query = query.Where(t => t.Date >= from);
        }

        if (filter.EndDate.HasValue)
        {
            // A date without a time means that whole day
            var to = DateTime.SpecifyKind(filter.EndDate.Value, DateTimeKind.Utc);
            query = to.TimeOfDay == TimeSpan.Zero
                ? query.Where(t => t.Date < to.AddDays(1))
                : query.Where(t => t.Date <= to);
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);

        if (filter.Type.HasValue)
            query = query.Where(t => t.Type == filter.Type.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Escaped, so "100%" looks for that text
            var text = filter.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            query = query.Where(t => EF.Functions.ILike(t.Description, $"%{text}%", "\\")
                || (t.Notes != null && EF.Functions.ILike(t.Notes, $"%{text}%", "\\")));
        }

        return query;
    }

    public Task<List<Transaction>> GetByCategoryAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default)
        => _context.Set<Transaction>().Where(t => t.UserId == userId && t.CategoryId == categoryId).ToListAsync(cancellationToken);

    public Task<bool> ImportExistsAsync(Guid importId, CancellationToken cancellationToken = default)
    {
        return _context.Set<Transaction>().AnyAsync(t => t.ImportId == importId, cancellationToken);
    }
}
