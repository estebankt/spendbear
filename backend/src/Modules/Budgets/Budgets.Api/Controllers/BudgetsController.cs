using SpendBear.SharedKernel.Extensions;
using Budgets.Api.Models;
using Budgets.Application.Features.Budgets.CreateBudget;
using Budgets.Application.Features.Budgets.DeleteBudget;
using Budgets.Application.Features.Budgets.GetBudgets;
using Budgets.Application.Features.Budgets.PauseBudget;
using Budgets.Application.Features.Budgets.UpdateBudget;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Budgets.Api.Controllers;

/// <summary>
/// Budget management and tracking
/// </summary>
[ApiController]
[Route("api/budgets")]
[Authorize]
public sealed class BudgetsController : ControllerBase
{
    private readonly CreateBudgetHandler _createBudgetHandler;
    private readonly GetBudgetsHandler _getBudgetsHandler;
    private readonly UpdateBudgetHandler _updateBudgetHandler;
    private readonly DeleteBudgetHandler _deleteBudgetHandler;
    private readonly PauseBudgetHandler _pauseBudgetHandler;

    public BudgetsController(
        CreateBudgetHandler createBudgetHandler,
        GetBudgetsHandler getBudgetsHandler,
        UpdateBudgetHandler updateBudgetHandler,
        DeleteBudgetHandler deleteBudgetHandler,
        PauseBudgetHandler pauseBudgetHandler)
    {
        _createBudgetHandler = createBudgetHandler;
        _getBudgetsHandler = getBudgetsHandler;
        _updateBudgetHandler = updateBudgetHandler;
        _deleteBudgetHandler = deleteBudgetHandler;
        _pauseBudgetHandler = pauseBudgetHandler;
    }

    /// <summary>
    /// Create a new budget
    /// </summary>
    /// <param name="request">Budget details including amount, period, category, and thresholds</param>
    /// <returns>The newly created budget</returns>
    /// <response code="201">Budget created successfully</response>
    /// <response code="400">Invalid budget data</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPost]
    public async Task<IActionResult> CreateBudget([FromBody] CreateBudgetRequest request)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var command = new CreateBudgetCommand(
            request.Name,
            request.Amount,
            request.Currency,
            request.Period,
            request.StartDate ?? DateTime.UtcNow.Date,
            request.CategoryId,
            request.WarningThreshold,
            request.AlertLevels
        );

        var validationResult = CreateBudgetValidator.Validate(command);
        if (validationResult.IsFailure)
            return BadRequest(validationResult.Error);

        var result = await _createBudgetHandler.Handle(command, userId.Value);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetBudgets), new { id = result.Value.Id }, result.Value)
            : BadRequest(result.Error);
    }

    /// <summary>
    /// Get budgets with optional filtering
    /// </summary>
    /// <param name="activeOnly">Filter to show only active budgets (within current period)</param>
    /// <param name="categoryId">Filter by specific category (null for global budgets)</param>
    /// <param name="date">Filter budgets active on this specific date</param>
    /// <param name="from">With to: every period that shares a day with this range. activeOnly and date are then ignored</param>
    /// <param name="to">Last day of the range, included</param>
    /// <returns>List of budgets matching the filters</returns>
    /// <response code="200">Budgets retrieved successfully</response>
    /// <response code="400">Invalid query parameters</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpGet]
    public async Task<IActionResult> GetBudgets(
        [FromQuery] bool activeOnly = false,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] DateTime? date = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var query = new GetBudgetsQuery(activeOnly, categoryId, date, from, to);
        var result = await _getBudgetsHandler.Handle(query, userId.Value);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    /// <summary>
    /// Update an existing budget
    /// </summary>
    /// <param name="id">Budget ID</param>
    /// <param name="request">Updated budget details</param>
    /// <returns>The updated budget</returns>
    /// <response code="200">Budget updated successfully</response>
    /// <response code="400">Invalid budget data or budget not found</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateBudget(Guid id, [FromBody] UpdateBudgetRequest request)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var command = new UpdateBudgetCommand(
            id,
            request.Name,
            request.Amount,
            request.Period,
            request.StartDate,
            request.CategoryId,
            request.WarningThreshold,
            request.AlertLevels
        );

        var result = await _updateBudgetHandler.Handle(command, userId.Value);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    /// <summary>
    /// Pause a budget, or resume it. A paused budget still counts and renews, but sends no alerts
    /// </summary>
    /// <response code="200">The budget</response>
    /// <response code="400">Budget not found</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPut("{id}/paused")]
    public async Task<IActionResult> PauseBudget(Guid id, [FromBody] PauseBudgetRequest request)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var result = await _pauseBudgetHandler.Handle(id, request.IsPaused, userId.Value);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    /// <summary>
    /// Delete a budget
    /// </summary>
    /// <param name="id">Budget ID to delete</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Budget deleted successfully</response>
    /// <response code="400">Budget not found or cannot be deleted</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteBudget(Guid id)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var command = new DeleteBudgetCommand(id);
        var result = await _deleteBudgetHandler.Handle(command, userId.Value);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }
}
