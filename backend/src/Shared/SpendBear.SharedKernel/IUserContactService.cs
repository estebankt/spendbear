namespace SpendBear.SharedKernel;

/// <summary>
/// Lets other modules reach a user without depending on the Identity module.
/// </summary>
public interface IUserContactService
{
    /// <summary>The user's email address, or null if the user doesn't exist.</summary>
    Task<string?> GetEmailAsync(Guid userId, CancellationToken cancellationToken = default);
}
