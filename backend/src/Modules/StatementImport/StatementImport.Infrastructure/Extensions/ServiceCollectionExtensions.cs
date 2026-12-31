using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.Infrastructure.Core.Extensions;
using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Domain.Repositories;
using StatementImport.Infrastructure.Persistence;
using StatementImport.Infrastructure.Persistence.Repositories;
using StatementImport.Infrastructure.Services;

namespace StatementImport.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStatementImportInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register DbContext with retry logic
        services.AddPostgreSqlContext<StatementImportDbContext>(configuration, migrationsHistoryTableSchema: "statement_import");

        // Register module-specific UnitOfWork
        services.AddScoped<IStatementImportUnitOfWork>(sp => sp.GetRequiredService<StatementImportDbContext>());

        // Register repositories
        services.AddScoped<IStatementUploadRepository, StatementUploadRepository>();
        services.AddScoped<IParsingProgressStore, ParsingProgressStore>();

        // Register services
        services.AddScoped<IPdfTextExtractor, PdfTextExtractor>();
        services.AddScoped<IStatementParsingService, OpenAiStatementParsingService>();
        services.AddScoped<ICategoryProvider, SpendingCategoryProvider>();
        services.AddScoped<IEventHandler<Spending.Domain.Events.CategoryDeletedEvent>, CategoryDeletedEventHandler>();
        services.AddScoped<IUserDataStore, StatementImportUserDataStore>();
        services.AddHostedService<StoredStatementCleanupService>();
        services.AddHostedService<StatementParsingWorker>();

        return services;
    }
}
