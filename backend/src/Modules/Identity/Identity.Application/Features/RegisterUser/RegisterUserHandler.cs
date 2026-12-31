using SpendBear.SharedKernel;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;

namespace Identity.Application.Features.RegisterUser;

public class RegisterUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IVerifiedEmailProvider _verifiedEmail;

    public RegisterUserHandler(IUserRepository userRepository, IVerifiedEmailProvider verifiedEmail)
    {
        _userRepository = userRepository;
        _verifiedEmail = verifiedEmail;
    }

    public async Task<Result<Guid>> Handle(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        // The app can ask twice: after a reload, or from two tabs
        if (await _userRepository.GetByAuth0IdAsync(command.Auth0UserId, cancellationToken) is { } existing)
            return Result.Success(existing.Id);

        // Never from the request: anyone could register with someone else's address
        var email = await _verifiedEmail.GetVerifiedEmailAsync(command.AccessToken, cancellationToken);
        if (email.IsFailure)
            return Result.Failure<Guid>(email.Error);

        var userResult = User.Create(command.Auth0UserId, email.Value, command.FirstName, command.LastName);
        if (userResult.IsFailure)
        {
            return Result.Failure<Guid>(userResult.Error);
        }

        if (await _userRepository.TryAddAsync(userResult.Value, cancellationToken))
            return Result.Success(userResult.Value.Id);

        // Taken: by the same customer a moment ago, or by someone else with this address
        return await _userRepository.GetByAuth0IdAsync(command.Auth0UserId, cancellationToken) is { } justAdded
            ? Result.Success(justAdded.Id)
            : Result.Failure<Guid>(new Error("User.EmailNotUnique", "Email is already in use."));
    }
}
