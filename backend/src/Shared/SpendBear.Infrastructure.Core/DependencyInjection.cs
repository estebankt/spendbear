using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SpendBear.Infrastructure.Core.Data;
using SpendBear.Infrastructure.Core.Events;
using SpendBear.Infrastructure.Core.Outbox;
using SpendBear.SharedKernel;

namespace SpendBear.Infrastructure.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        services.Configure<OutboxProcessorOptions>(configuration.GetSection("Outbox"));
        services.AddHostedService<OutboxProcessor>();
        services.AddScoped<IUserEventStore, UserEventStore>();
        services.AddHealthChecks()
            .AddCheck<OutboxHealthCheck>("events", tags: ["events"], timeout: TimeSpan.FromSeconds(10))
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"], timeout: TimeSpan.FromSeconds(10));

        return services;
    }
}
