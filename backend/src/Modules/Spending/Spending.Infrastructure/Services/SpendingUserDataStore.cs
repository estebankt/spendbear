using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;
using Spending.Domain.Entities;
using Spending.Infrastructure.Data;

namespace Spending.Infrastructure.Services;

public sealed class SpendingUserDataStore : IUserDataStore
{
    private readonly SpendingDbContext _context;

    public SpendingUserDataStore(SpendingDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyDictionary<string, object>> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        var names = await _context.Set<Category>().AsNoTracking()
            .Where(c => c.IsSystemCategory || c.UserId == userId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var transactions = await _context.Set<Transaction>().AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Date)
            .ToListAsync(cancellationToken);

        return new Dictionary<string, object>
        {
            ["categories"] = await _context.Set<Category>().AsNoTracking()
                .Where(c => !c.IsSystemCategory && c.UserId == userId)
                .OrderBy(c => c.Name)
                .Select(c => new { c.Id, c.Name, c.Description, c.Icon, c.Color })
                .ToListAsync(cancellationToken),
            ["transactions"] = transactions.Select(t => new
            {
                t.Id,
                Date = DateOnly.FromDateTime(t.Date),
                t.Type,
                t.Amount.Amount,
                t.Amount.Currency,
                t.Description,
                t.Notes,
                t.CategoryId,
                Category = names.GetValueOrDefault(t.CategoryId)
            }).ToList()
        };
    }


    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _context.Set<Transaction>().Where(t => t.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await _context.Set<Category>()
            .Where(c => !c.IsSystemCategory && c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
