using Budgets.Application.Features.Budgets.CreateBudget;
using Budgets.Application.Features.Budgets.DeleteBudget;
using Budgets.Application.Features.Budgets.GetBudgets;
using Budgets.Application.Features.Budgets.UpdateBudget;
using Budgets.Application.Features.Budgets.PauseBudget;
using Budgets.Application.Features.Budgets.RecalculateBudget;
using Budgets.Application.Features.Budgets.RenewBudget;
using Budgets.Application.Features.EventHandlers;
using Budgets.Application.Services;
using Budgets.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.SharedKernel;
using Spending.Domain.Events;

namespace Budgets.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddBudgetsApplication(this IServiceCollection services)
    {
        // Register handlers
        services.AddScoped<CreateBudgetHandler>();
        services.AddScoped<GetBudgetsHandler>();
        services.AddScoped<UpdateBudgetHandler>();
        services.AddScoped<DeleteBudgetHandler>();
        services.AddScoped<PauseBudgetHandler>();
        services.AddScoped<RecalculateBudgetHandler>();
        services.AddScoped<RenewBudgetHandler>();
        services.AddScoped<BudgetSpendingCalculator>();
        services.AddScoped<BudgetRenewer>();

        // Register event handlers with IEventHandler<T>, which is how the dispatcher finds them
        services.AddScoped<IEventHandler<TransactionCreatedEvent>, TransactionChangedEventHandler>();
        services.AddScoped<IEventHandler<TransactionUpdatedEvent>, TransactionChangedEventHandler>();
        services.AddScoped<IEventHandler<TransactionDeletedEvent>, TransactionChangedEventHandler>();
        services.AddScoped<IEventHandler<CategoryDeletedEvent>, CategoryDeletedEventHandler>();
        services.AddScoped<IEventHandler<BudgetCreatedEvent>, RecalculateBudgetHandler>();

        return services;
    }
}
