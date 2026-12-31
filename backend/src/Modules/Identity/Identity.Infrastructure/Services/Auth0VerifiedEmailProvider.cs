using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Identity.Application;
using Identity.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;

namespace Identity.Infrastructure.Services;

public sealed class Auth0VerifiedEmailProvider : IVerifiedEmailProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _userInfoUrl;
    private readonly ILogger<Auth0VerifiedEmailProvider> _logger;

    public Auth0VerifiedEmailProvider(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<Auth0VerifiedEmailProvider> logger)
    {
        _httpClient = httpClient;
        _userInfoUrl = $"https://{configuration["Auth0:Domain"]}/userinfo";
        _logger = logger;
    }

    public async Task<Result<string>> GetVerifiedEmailAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, _userInfoUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Auth0 userinfo answered {StatusCode}", (int)response.StatusCode);
                return Result.Failure<string>(IdentityErrors.EmailCheckFailed);
            }

            var userInfo = await response.Content.ReadFromJsonAsync<UserInfo>(cancellationToken);
            if (string.IsNullOrWhiteSpace(userInfo?.Email))
            {
                _logger.LogError("Auth0 userinfo has no email. The access token needs the email scope");
                return Result.Failure<string>(IdentityErrors.EmailCheckFailed);
            }

            return userInfo.EmailVerified
                ? Result.Success(userInfo.Email)
                : Result.Failure<string>(IdentityErrors.EmailNotVerified);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Could not reach Auth0 userinfo");
            return Result.Failure<string>(IdentityErrors.EmailCheckFailed);
        }
    }

    private sealed record UserInfo(
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("email_verified")] bool EmailVerified);
}
