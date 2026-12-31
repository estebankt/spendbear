using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;
using Notifications.Infrastructure.Persistence;

namespace Notifications.Infrastructure.Services;

public sealed class NotificationsUserDataStore : IUserDataStore
{
    private readonly NotificationsDbContext _context;

    public NotificationsUserDataStore(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyDictionary<string, object>> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        return new Dictionary<string, object>
        {
            ["notifications"] = await _context.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderBy(n => n.CreatedAt)
                .Select(n => new { n.Id, n.Type, n.Title, n.Message, n.CreatedAt, n.ReadAt })
                .ToListAsync(cancellationToken),
            ["alertPreferences"] = await _context.AlertPreferences.AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => new { p.NearLimit, p.OverLimit, p.DefaultWarningPercent })
                .ToListAsync(cancellationToken)
        };
    }


    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _context.Notifications.Where(n => n.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await _context.AlertPreferences.Where(p => p.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }
}
