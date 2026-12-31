using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Identity.Application;
using Identity.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;

namespace Identity.Infrastructure.Services;

/// <summary>Uses Auth0's Management API, which needs an application of its own. See documentation/OPERATIONS.md.</summary>
public sealed class Auth0LoginRemover : ILoginRemover
{
    private readonly HttpClient _httpClient;
    private readonly string _domain;
    private readonly string? _clientId;
    private readonly string? _clientSecret;
    private readonly ILogger<Auth0LoginRemover> _logger;

    public Auth0LoginRemover(HttpClient httpClient, IConfiguration configuration, ILogger<Auth0LoginRemover> logger)
    {
        _httpClient = httpClient;
        // The Management API isn't available under a custom domain
        _domain = configuration["Auth0:ManagementDomain"] is { Length: > 0 } domain ? domain : configuration["Auth0:Domain"]!;
        _clientId = configuration["Auth0:ManagementClientId"];
        _clientSecret = configuration["Auth0:ManagementClientSecret"];
        _logger = logger;
    }

    public async Task<Result> RemoveAsync(string auth0UserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_clientSecret))
        {
            // Deleting the customer's data must not depend on this
            _logger.LogCritical("A login stays behind in Auth0: Auth0:ManagementClientId and ManagementClientSecret are not set");
            return Result.Success();
        }

        try
        {
            using var tokenResponse = await _httpClient.PostAsJsonAsync($"https://{_domain}/oauth/token", new
            {
                grant_type = "client_credentials",
                client_id = _clientId,
                client_secret = _clientSecret,
                audience = $"https://{_domain}/api/v2/"
            }, cancellationToken);
            tokenResponse.EnsureSuccessStatusCode();
            var token = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);

            using var request = new HttpRequestMessage(
                HttpMethod.Delete, $"https://{_domain}/api/v2/users/{Uri.EscapeDataString(auth0UserId)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token?.AccessToken);
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode != HttpStatusCode.NotFound)
                response.EnsureSuccessStatusCode();
            return Result.Success();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Auth0 did not remove a login");
            return Result.Failure(IdentityErrors.LoginNotRemoved);
        }
    }

    private sealed record TokenResponse([property: JsonPropertyName("access_token")] string? AccessToken);
}
