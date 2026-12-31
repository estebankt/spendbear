using SpendBear.SharedKernel;

namespace Identity.Application.Abstractions;

public interface IVerifiedEmailProvider
{
    /// <summary>Asks Auth0 for the email of whoever holds this access token. Fails unless Auth0 has verified it.</summary>
    Task<Result<string>> GetVerifiedEmailAsync(string accessToken, CancellationToken cancellationToken = default);
}
