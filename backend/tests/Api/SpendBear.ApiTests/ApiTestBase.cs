using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace SpendBear.ApiTests;

/// <summary>
/// Base class for API tests. Each test has its own running API and its own PostgreSQL database.
/// </summary>
public abstract class ApiTestBase : IAsyncLifetime
{
    protected WebApplicationFactory<Program> Factory = null!;
    protected HttpClient Client = null!;

    protected string ConnectionString { get; private set; } = null!;

    protected Task StopDatabaseAsync() => TestDatabases.DropAsync(ConnectionString);

    public virtual async Task InitializeAsync()
    {
        ConnectionString = await TestDatabases.CreateAsync();
        Factory = CreateFactory(ConnectionString);
        Client = Factory.CreateClient();
    }

    internal static WebApplicationFactory<Program> CreateFactory(string connectionString)
        => new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    // Override connection string with test container
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = connectionString,
                        // Faster outbox polling for tests
                        ["Outbox:PollingIntervalMs"] = "200",
                        // All tests are the same user
                        ["RateLimits:RequestsPerMinute"] = "100000"
                    });
                });

                // Use minimal logging for tests
                builder.ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                });

                builder.ConfigureTestServices(services =>
                {
                    // It would send statements to OpenAI. Tests that need it add it with a fake AI
                    services.Remove(services.Single(d =>
                        d.ImplementationType == typeof(StatementImport.Infrastructure.Services.StatementParsingWorker)));

                    // Remove existing DbContext registrations and re-add with test connection string
                    RemoveAndRegisterDbContext<Spending.Infrastructure.Data.SpendingDbContext>(services, connectionString, "spending");
                    RemoveAndRegisterDbContext<Budgets.Infrastructure.Persistence.BudgetsDbContext>(services, connectionString, "budgets");
                    RemoveAndRegisterDbContext<Identity.Infrastructure.Data.IdentityDbContext>(services, connectionString, "identity");
                    RemoveAndRegisterDbContext<Notifications.Infrastructure.Persistence.NotificationsDbContext>(services, connectionString, "notifications");
                    RemoveAndRegisterDbContext<Analytics.Infrastructure.Persistence.AnalyticsDbContext>(services, connectionString, "analytics");
                    RemoveAndRegisterDbContext<StatementImport.Infrastructure.Persistence.StatementImportDbContext>(services, connectionString, "statement_import");
                });
            });

    private static void RemoveAndRegisterDbContext<TContext>(IServiceCollection services, string connectionString, string schema)
        where TContext : DbContext
    {
        // Remove existing registrations
        services.RemoveAll(typeof(DbContextOptions<TContext>));
        services.RemoveAll(typeof(TContext));

        // Register with test connection string
        services.AddDbContext<TContext>(options =>
            options.UseNpgsql(connectionString,
                b => b.MigrationsHistoryTable("__EFMigrationsHistory", schema)));
    }

    public virtual async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
        await TestDatabases.DropAsync(ConnectionString);
    }
}
