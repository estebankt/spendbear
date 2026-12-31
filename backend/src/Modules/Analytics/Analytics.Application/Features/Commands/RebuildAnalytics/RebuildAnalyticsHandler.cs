using Analytics.Application.Abstractions;
using Analytics.Application.Services;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;

namespace Analytics.Application.Features.Commands.RebuildAnalytics;

public sealed class RebuildAnalyticsHandler
{
    private readonly MonthlySnapshotCalculator _calculator;
    private readonly IAnalyticsUnitOfWork _unitOfWork;
    private readonly ILogger<RebuildAnalyticsHandler> _logger;

    public RebuildAnalyticsHandler(
        MonthlySnapshotCalculator calculator,
        IAnalyticsUnitOfWork unitOfWork,
        ILogger<RebuildAnalyticsHandler> logger)
    {
        _calculator = calculator;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(RebuildAnalyticsCommand command, CancellationToken cancellationToken)
    {
        // One save, so the customer never sees months missing halfway through
        var months = await _calculator.RecalculateAllAsync(command.UserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Rebuilt {Count} monthly snapshots for user {UserId}", months, command.UserId);
        return Result.Success();
    }
}
