using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SpendBear.ApiTests;

public class OperationsApiTests : ApiTestBase
{
    [Fact]
    public async Task Ready_FollowsTheDatabase_WhileHealthOnlyFollowsTheProcess()
    {
        (await Client.GetAsync("/health/ready")).StatusCode.Should().Be(HttpStatusCode.OK);

        await StopDatabaseAsync();

        (await Client.GetAsync("/health/ready")).StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await Client.GetAsync("/health/events")).StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await Client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void EveryEndpoint_NeedsSigningIn_ExceptTheseFew()
    {
        var open = Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAuthorizeData>() is null || e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => "/" + e.RoutePattern.RawText!.TrimStart('/'))
            .Where(route => !route.StartsWith("/scalar") && !route.StartsWith("/openapi")); // Only in development

        open.Should().BeEquivalentTo("/", "/health", "/health/ready", "/health/events");
    }
}
