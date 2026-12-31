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

    public async Task<(List<Transaction> Items, int TotalCount)> GetTransactionsAsync(
        Guid userId,
        DateTime? startDate,
        DateTime? endDate,
        Guid? categoryId,
        TransactionType? type,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Set<Transaction>()
            .Where(t => t.UserId == userId);

        if (startDate.HasValue)
        {
            // A date without a time zone, such as 2026-12-01, is a calendar date like the stored ones
            var from = DateTime.SpecifyKind(startDate.Value, DateTimeKind.Utc);
            query = query.Where(t => t.Date >= from);
        }

        if (endDate.HasValue)
        {
            // A date without a time means that whole day
            var to = DateTime.SpecifyKind(endDate.Value, DateTimeKind.Utc);
            query = to.TimeOfDay == TimeSpan.Zero
                ? query.Where(t => t.Date < to.AddDays(1))
                : query.Where(t => t.Date <= to);
        }

        if (categoryId.HasValue)
            query = query.Where(t => t.CategoryId == categoryId.Value);

        if (type.HasValue)
            query = query.Where(t => t.Type == type.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(t => t.Date)
            .ThenBy(t => t.Id) // Without a fixed order, rows can repeat or go missing between pages
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<bool> ImportExistsAsync(Guid importId, CancellationToken cancellationToken = default)
    {
        return _context.Set<Transaction>().AnyAsync(t => t.ImportId == importId, cancellationToken);
    }
}
