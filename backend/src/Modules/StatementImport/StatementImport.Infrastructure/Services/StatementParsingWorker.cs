using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StatementImport.Application.Features.ParseStatement;
using StatementImport.Domain.Repositories;

namespace StatementImport.Infrastructure.Services;

/// <summary>
/// Parses queued statements, a few at a time. Safe to run on several servers: each statement is
/// reserved by one of them, and picked up again if that server stops.
/// </summary>
public sealed class StatementParsingWorker : BackgroundService
{
    private const int Parallel = 4;
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Reservation = OpenAiStatementParsingService.Timeout + TimeSpan.FromMinutes(1);
    private static readonly TimeSpan KeepFailedText = TimeSpan.FromDays(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StatementParsingWorker> _logger;

    public StatementParsingWorker(IServiceScopeFactory scopeFactory, ILogger<StatementParsingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
        => Task.WhenAll(Enumerable.Range(0, Parallel)
            .Select(_ => RepeatAsync(ParseNextAsync, PollingInterval, stoppingToken))
            .Append(RepeatAsync(DeleteOldTextAsync, TimeSpan.FromHours(1), stoppingToken)));

    /// <summary>Repeats right away while there was something to do.</summary>
    private async Task RepeatAsync(Func<CancellationToken, Task<bool>> step, TimeSpan pause, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var didSomething = false;
            try
            {
                didSomething = await step(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Statement parsing failed, will try again");
            }
            catch (Exception)
            {
                return; // Shutting down. A reserved statement is picked up again later
            }

            if (!didSomething)
                await Task.Delay(pause, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async Task<bool> ParseNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var uploadId = await scope.ServiceProvider.GetRequiredService<IStatementUploadRepository>()
            .ClaimNextForParsingAsync(DateTime.UtcNow, Reservation, cancellationToken);
        if (uploadId is null)
            return false;

        try
        {
            await scope.ServiceProvider.GetRequiredService<ParseStatementHandler>().Handle(uploadId.Value, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The customer cancelled it or deleted their account meanwhile, so the result isn't needed
            _logger.LogInformation("Statement {UploadId} changed while it was parsed", uploadId);
        }
        return true;
    }

    private async Task<bool> DeleteOldTextAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IStatementUploadRepository>()
            .DeleteTextOfFailedAsync(DateTime.UtcNow - KeepFailedText, cancellationToken);
        return false;
    }
}
