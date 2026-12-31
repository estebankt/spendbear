using Identity.Application.Abstractions;
using Identity.Domain.Repositories;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;

namespace Identity.Application.Features.DeleteAccount;

public sealed class DeleteAccountHandler
{
    private const int MaxRounds = 20;

    private readonly IUserRepository _userRepository;
    private readonly IEnumerable<IUserDataStore> _stores;
    private readonly IUserEventStore _events;
    private readonly ILoginRemover _login;
    private readonly ILogger<DeleteAccountHandler> _logger;

    public DeleteAccountHandler(
        IUserRepository userRepository,
        IEnumerable<IUserDataStore> stores,
        IUserEventStore events,
        ILoginRemover login,
        ILogger<DeleteAccountHandler> logger)
    {
        _userRepository = userRepository;
        _stores = stores;
        _events = events;
        _login = login;
        _logger = logger;
    }

    /// <summary>
    /// Deletes everything about the user, the user last. If a step fails, the account is still
    /// there and the customer can try again: every step is safe to repeat.
    /// </summary>
    public async Task<Result> Handle(string auth0UserId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByAuth0IdAsync(auth0UserId, cancellationToken);
        if (user is null)
            return Result.Failure(IdentityErrors.UserNotFound);

        // The customer is promised that the login goes too, so don't delete half
        if (!_login.IsAvailable)
        {
            _logger.LogCritical("Accounts can't be deleted: Auth0:ManagementClientId and ManagementClientSecret are not set. See documentation/OPERATIONS.md");
            return Result.Failure(IdentityErrors.DeletionUnavailable);
        }

        // An event handled meanwhile can write a total, an alert or another event. So repeat until
        // a round finds no events: nothing was being handled then, and nothing follows.
        var round = 0;
        do
        {
            if (++round > MaxRounds)
                throw new InvalidOperationException($"New data kept arriving while deleting the account {user.Id}");

            foreach (var store in _stores)
                await store.DeleteAsync(user.Id, cancellationToken);
        }
        while (await _events.DeleteAsync(user.Id, cancellationToken) > 0);

        // Before the user, who could otherwise not ask again
        var login = await _login.RemoveAsync(auth0UserId, cancellationToken);
        if (login.IsFailure)
            return login;

        await _userRepository.DeleteAsync(user, cancellationToken);
        await _userRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted the account {UserId}", user.Id);
        return Result.Success();
    }
}
