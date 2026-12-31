using Budgets.Application.Abstractions;
using Budgets.Domain.Repositories;
using Budgets.Infrastructure.Persistence;
using Budgets.Infrastructure.Persistence.Repositories;
using Budgets.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.Infrastructure.Core.Extensions;
using SpendBear.SharedKernel;

namespace Budgets.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBudgetsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register DbContext with retry logic
        services.AddPostgreSqlContext<BudgetsDbContext>(configuration, migrationsHistoryTableSchema: "budgets");

        services.AddScoped<IBudgetRepository, BudgetRepository>();
        services.AddScoped<IBudgetsUnitOfWork, UnitOfWork>();

        services.AddScoped<IUserDataStore, BudgetsUserDataStore>();

        services.AddHostedService<BudgetMaintenanceService>();

        return services;
    }
}
