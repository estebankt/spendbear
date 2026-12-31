using SpendBear.SharedKernel.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Application.Features.Commands.MarkAllNotificationsAsRead;
using Notifications.Application.Features.Commands.MarkNotificationAsRead;
using Notifications.Application.Features.Queries.GetNotifications;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;
using Notifications.Domain.Repositories;
using System.Security.Claims;

namespace Notifications.Api.Controllers;

/// <summary>
/// User notification management
/// </summary>
[Authorize]
[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly GetNotificationsHandler _getNotificationsHandler;
    private readonly MarkNotificationAsReadHandler _markAsReadHandler;
    private readonly MarkAllNotificationsAsReadHandler _markAllAsReadHandler;
    private readonly IAlertPreferencesRepository _preferences;

    public NotificationsController(
        GetNotificationsHandler getNotificationsHandler,
        MarkNotificationAsReadHandler markAsReadHandler,
        MarkAllNotificationsAsReadHandler markAllAsReadHandler,
        IAlertPreferencesRepository preferences)
    {
        _getNotificationsHandler = getNotificationsHandler;
        _markAsReadHandler = markAsReadHandler;
        _markAllAsReadHandler = markAllAsReadHandler;
        _preferences = preferences;
    }

    /// <summary>
    /// Get notifications with optional filtering and pagination
    /// </summary>
    /// <param name="status">Filter by notification status (Pending, Read, Dismissed)</param>
    /// <param name="type">Filter by notification type (BudgetWarning, BudgetExceeded, etc.)</param>
    /// <param name="unreadOnly">Show only unread notifications</param>
    /// <param name="pageNumber">Page number for pagination (default: 1)</param>
    /// <param name="pageSize">Number of items per page (default: 50)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paginated list of notifications</returns>
    /// <response code="200">Notifications retrieved successfully</response>
    /// <response code="400">Invalid query parameters</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] NotificationStatus? status = null,
        [FromQuery] NotificationType? type = null,
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized();

        var query = new GetNotificationsQuery(
            userId.Value,
            status,
            type,
            unreadOnly,
            pageNumber,
            pageSize);

        var result = await _getNotificationsHandler.Handle(query, cancellationToken);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Mark a notification as read
    /// </summary>
    /// <param name="id">Notification ID to mark as read</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content on success</returns>
    /// <response code="204">Notification marked as read successfully</response>
    /// <response code="400">Invalid request</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <response code="403">User does not have permission to modify this notification</response>
    /// <response code="404">Notification not found</response>
    [HttpPut("{id}/read")]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized();

        var command = new MarkNotificationAsReadCommand(id, userId.Value);
        var result = await _markAsReadHandler.Handle(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code == "Notification.NotFound")
                return NotFound(result.Error);

            if (result.Error.Code == "Notification.Unauthorized")
                return Forbid();

            return BadRequest(result.Error);
        }

        return NoContent();
    }

    /// <summary>
    /// Mark all of the customer's notifications as read
    /// </summary>
    /// <response code="204">None are unread any more</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPut("read")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized();

        await _markAllAsReadHandler.Handle(userId.Value, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Which budget alerts the customer wants
    /// </summary>
    /// <response code="200">The preferences. All alerts are on until the customer changes them</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpGet("preferences")]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized();

        var preferences = await _preferences.GetAsync(userId.Value, cancellationToken);
        return Ok(new AlertPreferencesModel(preferences.NearLimit, preferences.OverLimit, preferences.DefaultWarningPercent));
    }

    /// <summary>
    /// Change which budget alerts the customer wants
    /// </summary>
    /// <response code="200">The saved preferences</response>
    /// <response code="400">The percentage is not between 1 and 100</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPut("preferences")]
    public async Task<IActionResult> SavePreferences(AlertPreferencesModel request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized();

        var preferences = AlertPreferences.Create(userId.Value, request.NearLimit, request.OverLimit, request.DefaultWarningPercent);
        if (preferences.IsFailure)
            return BadRequest(preferences.Error);

        await _preferences.SaveAsync(preferences.Value, cancellationToken);
        return Ok(request);
    }
}

/// <param name="NearLimit">Tell me when a budget reaches its warning percentage</param>
/// <param name="OverLimit">Tell me when a budget is exceeded</param>
/// <param name="DefaultWarningPercent">Suggested for new budgets, 1 to 100</param>
public sealed record AlertPreferencesModel(bool NearLimit, bool OverLimit, decimal DefaultWarningPercent);
