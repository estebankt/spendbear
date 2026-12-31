using Identity.Domain.Repositories;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;

namespace Identity.Application.Features.DeleteAccount;

public sealed class DeleteAccountHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IEnumerable<IUserDataStore> _stores;
    private readonly IUserEventStore _events;
    private readonly ILogger<DeleteAccountHandler> _logger;

    public DeleteAccountHandler(
        IUserRepository userRepository,
        IEnumerable<IUserDataStore> stores,
        IUserEventStore events,
        ILogger<DeleteAccountHandler> logger)
    {
        _userRepository = userRepository;
        _stores = stores;
        _events = events;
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

        // Twice, because an event handled meanwhile can write a total or an alert again.
        // Once the events are gone, nothing does.
        await DeleteFromStoresAsync(user.Id, cancellationToken);
        await _events.DeleteAsync(user.Id, cancellationToken);
        await DeleteFromStoresAsync(user.Id, cancellationToken);

        await _userRepository.DeleteAsync(user, cancellationToken);
        await _userRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted the account {UserId}", user.Id);
        return Result.Success();
    }

    private async Task DeleteFromStoresAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var store in _stores)
            await store.DeleteAsync(userId, cancellationToken);
    }
}
