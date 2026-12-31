using SpendBear.SharedKernel;

namespace Identity.Application.Abstractions;

public interface ILoginRemover
{
    /// <summary>False when the access to Auth0 is not set up, so no login can be removed.</summary>
    bool IsAvailable { get; }

    /// <summary>Removes the login that Auth0 keeps for a customer. Safe to repeat.</summary>
    Task<Result> RemoveAsync(string auth0UserId, CancellationToken cancellationToken = default);
}
