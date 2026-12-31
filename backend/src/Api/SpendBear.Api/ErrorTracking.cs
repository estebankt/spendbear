using Azure.Monitor.OpenTelemetry.AspNetCore;

namespace SpendBear.Api;

/// <summary>Sends errors and slow requests to Azure Application Insights, when it is set up.</summary>
public static class ErrorTracking
{
    public static void AddErrorTracking(this WebApplicationBuilder builder)
    {
        // Serilog writes to the console itself. It passes everything on to the providers added after this
        builder.Logging.ClearProviders();

        // Azure sets this when Application Insights is connected to the app
        var connectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
        {
            options.ConnectionString = connectionString;
            // Keep every log line, also of requests that are left out to save costs
            options.EnableTraceBasedLogsSampler = false;
        });
    }

    /// <summary>Takes errors from the customer's browser, so that they end up with ours.</summary>
    public static void MapBrowserErrors(this WebApplication app)
    {
        app.MapPost("/api/client-errors", (BrowserError error, ILoggerFactory loggers) =>
        {
            loggers.CreateLogger("Browser").LogError(
                "Error in the browser on {Page}: {Message} {Stack}",
                Shorten(error.Page, 200), Shorten(error.Message, 500), Shorten(error.Stack, 4000));
            return Results.NoContent();
        }).RequireAuthorization();
    }

    // Without line breaks, so nobody can fake other log lines
    private static string Shorten(string? text, int length)
    {
        var line = (text ?? string.Empty).ReplaceLineEndings(" | ");
        return line.Length <= length ? line : line[..length];
    }

    private sealed record BrowserError(string? Page, string? Message, string? Stack);
}
