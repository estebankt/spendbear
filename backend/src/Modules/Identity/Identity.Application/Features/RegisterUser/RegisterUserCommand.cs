namespace Identity.Application.Features.RegisterUser;

public record RegisterUserCommand(string Auth0UserId, string AccessToken, string FirstName, string LastName);
