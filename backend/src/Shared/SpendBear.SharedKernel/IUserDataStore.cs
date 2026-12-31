namespace SpendBear.SharedKernel;

/// <summary>
/// Everything one module stores about a user. Each module that keeps user data registers one,
/// so exporting and deleting an account covers all of them.
/// </summary>
public interface IUserDataStore
{
    /// <summary>The data by section name, for the customer's own copy.</summary>
    Task<IReadOnlyDictionary<string, object>> ExportAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Deletes all of it. Safe to repeat.</summary>
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Deletes the stored events of a user, which carry a copy of their data.</summary>
public interface IUserEventStore
{
    /// <summary>
    /// Waits for an event that is being handled right now. Safe to repeat. Returns how many events
    /// there were: handling one can store more data and events, so only 0 means that nothing follows.
    /// </summary>
    Task<int> DeleteAsync(Guid userId, CancellationToken cancellationToken);
}
