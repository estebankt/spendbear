using FluentValidation;
using Identity.Application;
using Identity.Application.Features.DeleteAccount;
using Identity.Application.Features.ExportAccount;
using Identity.Application.Features.GetProfile;
using Identity.Application.Features.RegisterUser;
using Identity.Application.Features.UpdateProfile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SpendBear.SharedKernel;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace Identity.Api.Controllers;

/// <summary>
/// Identity and user profile management endpoints
/// </summary>
[ApiController]
[Route("api/identity")]
public class IdentityController : ControllerBase
{
    private readonly RegisterUserHandler _registerUserHandler;
    private readonly GetProfileHandler _getProfileHandler;
    private readonly UpdateProfileHandler _updateProfileHandler;
    private readonly ExportAccountHandler _exportAccountHandler;
    private readonly DeleteAccountHandler _deleteAccountHandler;
    private readonly IValidator<RegisterUserCommand> _registerValidator;
    private readonly IValidator<UpdateProfileCommand> _updateValidator;

    public IdentityController(
        RegisterUserHandler registerUserHandler,
        GetProfileHandler getProfileHandler,
        UpdateProfileHandler updateProfileHandler,
        ExportAccountHandler exportAccountHandler,
        DeleteAccountHandler deleteAccountHandler,
        IValidator<RegisterUserCommand> registerValidator,
        IValidator<UpdateProfileCommand> updateValidator)
    {
        _registerUserHandler = registerUserHandler;
        _getProfileHandler = getProfileHandler;
        _updateProfileHandler = updateProfileHandler;
        _exportAccountHandler = exportAccountHandler;
        _deleteAccountHandler = deleteAccountHandler;
        _registerValidator = registerValidator;
        _updateValidator = updateValidator;
    }

    /// <summary>
    /// Register a new user in the system
    /// </summary>
    /// <param name="request">The user's name. The email comes from Auth0</param>
    /// <returns>The newly created user's ID</returns>
    /// <response code="200">User successfully registered</response>
    /// <response code="400">Invalid registration data or user already exists</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPost("register")]
    [Authorize]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var auth0Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(auth0Id)) return Unauthorized();

        var accessToken = AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            ? header.Parameter ?? string.Empty
            : string.Empty;
        var command = new RegisterUserCommand(auth0Id, accessToken, request.FirstName, request.LastName);
        var validation = await _registerValidator.ValidateAsync(command);
        if (!validation.IsValid)
            return BadRequest(new Error("User.Invalid", validation.Errors[0].ErrorMessage));


        var result = await _registerUserHandler.Handle(command);

        if (result.IsFailure)
        {
            return BadRequest(result.Error);
        }

        return Ok(new { UserId = result.Value });
    }

    /// <summary>
    /// Get the authenticated user's profile information
    /// </summary>
    /// <returns>User profile details</returns>
    /// <response code="200">Profile retrieved successfully</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <response code="404">User profile not found</response>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetProfile()
    {
        var auth0Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(auth0Id)) return Unauthorized();

        var query = new GetProfileQuery(Auth0UserId: auth0Id);
        var result = await _getProfileHandler.Handle(query);

        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        return Ok(result.Value);
    }
    /// <summary>
    /// Update the authenticated user's profile
    /// </summary>
    /// <param name="request">Updated profile details</param>
    /// <returns>No content on success</returns>
    /// <response code="200">Profile updated successfully</response>
    /// <response code="400">Invalid profile data</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <response code="404">User profile not found</response>
    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var auth0Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(auth0Id)) return Unauthorized();

        var command = new UpdateProfileCommand(auth0Id, request.FirstName, request.LastName);
        var validation = await _updateValidator.ValidateAsync(command);
        if (!validation.IsValid)
            return BadRequest(new Error("User.Invalid", validation.Errors[0].ErrorMessage));

        var result = await _updateProfileHandler.Handle(command);

        if (result.IsFailure)
        {
            return result.Error.Code == "User.NotFound"
                ? NotFound(result.Error)
                : BadRequest(result.Error);
        }

        return Ok();
    }

    /// <summary>
    /// Download everything stored about the authenticated user
    /// </summary>
    /// <response code="200">The user's data as JSON</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <response code="404">User profile not found</response>
    [HttpGet("me/export")]
    [Authorize]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        var auth0Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(auth0Id)) return Unauthorized();

        var result = await _exportAccountHandler.Handle(auth0Id, cancellationToken);
        return result.IsFailure ? NotFound(result.Error) : Ok(result.Value);
    }

    /// <summary>
    /// Delete the authenticated user and everything stored about them. This cannot be undone.
    /// </summary>
    /// <response code="204">Account deleted</response>
    /// <response code="503">User.LoginNotRemoved: the data is gone, but Auth0 didn't remove the login. Ask again.
    /// User.DeletionUnavailable: removing logins is not set up, and nothing was deleted</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <response code="404">User profile not found</response>
    [HttpDelete("me")]
    [Authorize]
    public async Task<IActionResult> Delete()
    {
        var auth0Id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(auth0Id)) return Unauthorized();

        // No cancellation: closing the page must not leave the account half deleted
        var result = await _deleteAccountHandler.Handle(auth0Id);
        if (result.IsSuccess)
            return NoContent();
        return result.Error == IdentityErrors.LoginNotRemoved || result.Error == IdentityErrors.DeletionUnavailable
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, result.Error)
            : NotFound(result.Error);
    }
}

/// <summary>
/// User registration request
/// </summary>
/// <param name="FirstName">User's first name</param>
/// <param name="LastName">User's last name</param>
public record RegisterRequest(string FirstName, string LastName);

/// <summary>
/// Update profile request
/// </summary>
/// <param name="FirstName">User's first name</param>
/// <param name="LastName">User's last name</param>
public record UpdateProfileRequest(string FirstName, string LastName);
