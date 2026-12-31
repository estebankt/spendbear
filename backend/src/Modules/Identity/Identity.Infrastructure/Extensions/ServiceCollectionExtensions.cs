using Identity.Application.Abstractions;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Data.Repositories;
using Identity.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.SharedKernel;

namespace Identity.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();

        services.AddHttpClient<IVerifiedEmailProvider, Auth0VerifiedEmailProvider>(
            client => client.Timeout = TimeSpan.FromSeconds(8));

        services.AddHttpClient<ILoginRemover, Auth0LoginRemover>(
            client => client.Timeout = TimeSpan.FromSeconds(8));

        // Cross-module read service
        services.AddScoped<IUserContactService, UserContactService>();

        return services;
    }
}
