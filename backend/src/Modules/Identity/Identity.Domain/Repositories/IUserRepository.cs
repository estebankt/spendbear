using SpendBear.SharedKernel;
using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IUserRepository : IRepository<User>
{
    /// <summary>False when the login or the email address already has an account.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken = default);
    Task<User?> GetByAuth0IdAsync(string auth0Id, CancellationToken cancellationToken = default);
}
