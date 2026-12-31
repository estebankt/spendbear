using SpendBear.SharedKernel;

namespace Identity.Application.Abstractions;

public interface ILoginRemover
{
    /// <summary>Removes the login that Auth0 keeps for a customer. Safe to repeat.</summary>
    Task<Result> RemoveAsync(string auth0UserId, CancellationToken cancellationToken = default);
}
