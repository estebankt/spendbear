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
        // Check if user already exists
        if (await _userRepository.GetByAuth0IdAsync(command.Auth0UserId, cancellationToken) != null)
        {
            return Result.Failure<Guid>(new Error("User.AlreadyExists", "User with this Auth0 ID already exists."));
        }

        // Never from the request: anyone could register with someone else's address
        var email = await _verifiedEmail.GetVerifiedEmailAsync(command.AccessToken, cancellationToken);
        if (email.IsFailure)
            return Result.Failure<Guid>(email.Error);

        if (!await _userRepository.IsEmailUniqueAsync(email.Value, cancellationToken))
        {
            return Result.Failure<Guid>(new Error("User.EmailNotUnique", "Email is already in use."));
        }

        var userResult = User.Create(command.Auth0UserId, email.Value, command.FirstName, command.LastName);
        if (userResult.IsFailure)
        {
            return Result.Failure<Guid>(userResult.Error);
        }

        await _userRepository.AddAsync(userResult.Value, cancellationToken);
        await _userRepository.UnitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(userResult.Value.Id);
    }
}
