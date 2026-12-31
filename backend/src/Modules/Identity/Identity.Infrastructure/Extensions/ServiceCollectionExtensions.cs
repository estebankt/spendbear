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

        // Cross-module read service
        services.AddScoped<IUserContactService, UserContactService>();

        return services;
    }
}
