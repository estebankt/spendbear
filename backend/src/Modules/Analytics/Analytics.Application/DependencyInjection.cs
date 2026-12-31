using Microsoft.Extensions.DependencyInjection;
using Analytics.Application.Features.Commands.RebuildAnalytics;
using Analytics.Application.Features.EventHandlers;
using Analytics.Application.Services;
using SpendBear.SharedKernel;
using Spending.Domain.Events;

namespace Analytics.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAnalyticsApplication(this IServiceCollection services)
    {
        // No MediatR as per project guidelines.
        // Handlers will be registered directly where needed.
        services.AddScoped<IEventHandler<TransactionCreatedEvent>, TransactionChangedEventHandler>();
        services.AddScoped<IEventHandler<TransactionUpdatedEvent>, TransactionChangedEventHandler>();
        services.AddScoped<IEventHandler<TransactionDeletedEvent>, TransactionChangedEventHandler>();

        services.AddScoped<Features.Queries.GetMonthlySummary.GetMonthlySummaryHandler>();
        services.AddScoped<Features.Queries.GetRangeSummary.GetRangeSummaryHandler>();
        services.AddScoped<RebuildAnalyticsHandler>();
        services.AddScoped<MonthlySnapshotCalculator>();

        return services;
    }
}
