using Microsoft.EntityFrameworkCore;
using Notifications.Domain.Entities;
using Notifications.Domain.Repositories;

namespace Notifications.Infrastructure.Persistence.Repositories;

public sealed class AlertPreferencesRepository : IAlertPreferencesRepository
{
    private readonly NotificationsDbContext _context;

    public AlertPreferencesRepository(NotificationsDbContext context)
    {
        _context = context;
    }

    public async Task<AlertPreferences> GetAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _context.AlertPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? AlertPreferences.Default(userId);

    // In one statement, because two quick changes can both be the first
    public Task SaveAsync(AlertPreferences preferences, CancellationToken cancellationToken = default)
        => _context.Database.ExecuteSqlAsync($"""
            INSERT INTO notifications."AlertPreferences" ("UserId", "NearLimit", "OverLimit", "DefaultWarningPercent")
            VALUES ({preferences.UserId}, {preferences.NearLimit}, {preferences.OverLimit}, {preferences.DefaultWarningPercent})
            ON CONFLICT ("UserId") DO UPDATE
            SET "NearLimit" = EXCLUDED."NearLimit", "OverLimit" = EXCLUDED."OverLimit",
                "DefaultWarningPercent" = EXCLUDED."DefaultWarningPercent"
            """, cancellationToken);
}
