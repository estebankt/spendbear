using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;
using Analytics.Infrastructure.Persistence;

namespace Analytics.Infrastructure.Services;

public sealed class AnalyticsUserDataStore : IUserDataStore
{
    private readonly AnalyticsDbContext _context;

    public AnalyticsUserDataStore(AnalyticsDbContext context)
    {
        _context = context;
    }

    // Monthly totals are calculated from the transactions, which are exported already
    public Task<IReadOnlyDictionary<string, object>> ExportAsync(Guid userId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyDictionary<string, object>>(new Dictionary<string, object>());


    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _context.AnalyticSnapshots.Where(s => s.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }
}
