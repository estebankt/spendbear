using Notifications.Domain.Entities;

namespace Notifications.Domain.Repositories;

public interface IAlertPreferencesRepository
{
    /// <summary>The customer's preferences, or the defaults.</summary>
    Task<AlertPreferences> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task SaveAsync(AlertPreferences preferences, CancellationToken cancellationToken = default);
}
