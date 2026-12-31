using Analytics.Application.DTOs;
using Analytics.Application.Features.Commands.RebuildAnalytics;
using Analytics.Application.Features.Queries.GetMonthlySummary;
using Analytics.Application.Features.Queries.GetRangeSummary;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SpendBear.SharedKernel;
using SpendBear.SharedKernel.Extensions;

namespace Analytics.Api.Controllers;

/// <summary>
/// Financial analytics and reporting
/// </summary>
[ApiController]
[Route("api/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly GetMonthlySummaryHandler _getMonthlySummaryHandler;
    private readonly GetRangeSummaryHandler _getRangeSummaryHandler;
    private readonly RebuildAnalyticsHandler _rebuildAnalyticsHandler;

    public AnalyticsController(
        GetMonthlySummaryHandler getMonthlySummaryHandler,
        GetRangeSummaryHandler getRangeSummaryHandler,
        RebuildAnalyticsHandler rebuildAnalyticsHandler)
    {
        _getMonthlySummaryHandler = getMonthlySummaryHandler;
        _getRangeSummaryHandler = getRangeSummaryHandler;
        _rebuildAnalyticsHandler = rebuildAnalyticsHandler;
    }

    /// <summary>
    /// Get monthly financial summary including income, expenses, and spending by category
    /// </summary>
    /// <param name="year">Year for the summary (2000-2100)</param>
    /// <param name="month">Month for the summary (1-12)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Monthly summary with total income, expenses, net balance, and category breakdowns</returns>
    /// <response code="200">Monthly summary retrieved successfully</response>
    /// <response code="400">Invalid year or month parameters</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpGet("summary/monthly")]
    [ProducesResponseType(typeof(MonthlySummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetMonthlySummary([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        if (year < 2000 || year > 2100 || month < 1 || month > 12)
        {
            return BadRequest("Invalid year or month");
        }

        var query = new GetMonthlySummaryQuery(userId.Value, month, year);
        var result = await _getMonthlySummaryHandler.Handle(query, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Income and spending between two days, both included, with the period before it to compare with
    /// </summary>
    /// <param name="from">First day, such as 2026-12-01</param>
    /// <param name="to">Last day, such as 2026-12-31. At most ten years after the first</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <response code="200">Totals by category, and spending per day</response>
    /// <response code="400">A day is missing, or the range is backwards or too long</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(RangeSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRangeSummary([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        if (from is null || to is null)
            return BadRequest(new Error("Analytics.InvalidRange", "Choose a first and a last day."));

        var result = await _getRangeSummaryHandler.Handle(new GetRangeSummaryQuery(userId.Value, from.Value, to.Value), cancellationToken);
        return result.IsFailure ? BadRequest(result.Error) : Ok(result.Value);
    }

    /// <summary>
    /// Rebuild analytics snapshots from transaction data
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success message when rebuild completes</returns>
    /// <response code="200">Analytics rebuilt successfully</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPost("rebuild")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RebuildAnalytics(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var command = new RebuildAnalyticsCommand(userId.Value);
        var result = await _rebuildAnalyticsHandler.Handle(command, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new { Message = "Analytics rebuilt successfully" });
    }
}
