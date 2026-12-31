using Identity.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Identity.Application.Features.ExportAccount;

public sealed class ExportAccountHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IEnumerable<IUserDataStore> _stores;

    public ExportAccountHandler(IUserRepository userRepository, IEnumerable<IUserDataStore> stores)
    {
        _userRepository = userRepository;
        _stores = stores;
    }

    /// <summary>Everything stored about the user, by section name.</summary>
    public async Task<Result<Dictionary<string, object>>> Handle(
        string auth0UserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByAuth0IdAsync(auth0UserId, cancellationToken);
        if (user is null)
            return Result.Failure<Dictionary<string, object>>(IdentityErrors.UserNotFound);

        var export = new Dictionary<string, object>
        {
            ["exportedAt"] = DateTime.UtcNow,
            ["profile"] = new { user.Email, user.FirstName, user.LastName, user.CreatedAt }
        };

        foreach (var store in _stores)
        {
            foreach (var (section, data) in await store.ExportAsync(user.Id, cancellationToken))
                export[section] = data;
        }

        return Result.Success(export);
    }
}
