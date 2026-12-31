using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Spending.Application.Features.Categories.CreateCategory;
using Spending.Application.Features.Categories.DeleteCategory;
using Spending.Application.Features.Categories.GetCategories;
using Spending.Application.Features.Categories.UpdateCategory;
using System.Security.Claims;
using SpendBear.SharedKernel.Extensions;

namespace Spending.Api.Controllers;

/// <summary>
/// Transaction category management
/// </summary>
[ApiController]
[Route("api/spending/categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly CreateCategoryHandler _createCategoryHandler;
    private readonly GetCategoriesHandler _getCategoriesHandler;
    private readonly UpdateCategoryHandler _updateCategoryHandler;
    private readonly DeleteCategoryHandler _deleteCategoryHandler;

    public CategoriesController(
        CreateCategoryHandler createCategoryHandler,
        GetCategoriesHandler getCategoriesHandler,
        UpdateCategoryHandler updateCategoryHandler,
        DeleteCategoryHandler deleteCategoryHandler)
    {
        _createCategoryHandler = createCategoryHandler;
        _getCategoriesHandler = getCategoriesHandler;
        _updateCategoryHandler = updateCategoryHandler;
        _deleteCategoryHandler = deleteCategoryHandler;
    }

    /// <summary>
    /// Create a new personal transaction category
    /// </summary>
    /// <param name="request">Category details including name and optional description</param>
    /// <returns>The newly created category</returns>
    /// <response code="201">Category created successfully</response>
    /// <response code="400">Invalid category data, category name already exists, or name conflicts with system category</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <remarks>
    /// Note: You cannot create a category with the same name as a system category.
    /// System categories are read-only and available to all users.
    /// </remarks>
    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var command = new CreateCategoryCommand(request.Name, request.Description, request.Icon, request.Color);

        var result = await _createCategoryHandler.Handle(command, userId.Value);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return CreatedAtAction(
            nameof(CreateCategory),
            new { id = result.Value.Id },
            result.Value
        );
    }

    /// <summary>
    /// Get all available categories for the authenticated user
    /// </summary>
    /// <returns>List of all available categories (system categories + user's personal categories)</returns>
    /// <response code="200">Categories retrieved successfully. Includes system categories (read-only) and user's personal categories.</response>
    /// <response code="401">Missing or invalid authentication token</response>
    /// <remarks>
    /// Returns both system-wide categories (isSystemCategory: true) and your personal categories (isSystemCategory: false).
    /// System categories are ordered first, followed by personal categories, all sorted alphabetically within their groups.
    /// System categories cannot be modified or deleted.
    /// </remarks>
    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var query = new GetCategoriesQuery();
        var result = await _getCategoriesHandler.Handle(query, userId.Value);

        if (result.IsFailure)
            return BadRequest(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Change one of your own categories. Transactions and budgets that use it keep it
    /// </summary>
    /// <response code="200">The changed category</response>
    /// <response code="400">Invalid data, a name that is taken, or not one of your own categories</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateCategoryRequest request)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var result = await _updateCategoryHandler.Handle(
            new UpdateCategoryCommand(id, request.Name, request.Description, request.Icon, request.Color), userId.Value);

        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    /// <summary>
    /// Delete one of your own categories
    /// </summary>
    /// <param name="id">Category to delete</param>
    /// <param name="moveTo">Category that takes over its transactions, budgets and open imports</param>
    /// <response code="204">Category deleted. Budgets follow within seconds</response>
    /// <response code="400">Not one of your own categories, or no usable category to move to</response>
    /// <response code="401">Missing or invalid authentication token</response>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategory(Guid id, [FromQuery] Guid moveTo)
    {
        var userId = User.GetUserId();
        if (userId == null)
            return Unauthorized(new { Error = "User ID not found in token" });

        var result = await _deleteCategoryHandler.Handle(new DeleteCategoryCommand(id, moveTo), userId.Value);

        return result.IsSuccess ? NoContent() : BadRequest(result.Error);
    }
}

/// <summary>
/// Request to create a new personal category
/// </summary>
/// <param name="Name">Category name (must be unique and not conflict with system categories)</param>
/// <param name="Description">Optional category description</param>
/// <param name="Icon">Optional name of a Material Symbol, such as "coffee"</param>
/// <param name="Color">Optional: clay, steel, olive, mauve, teal, green or gray</param>
public record CreateCategoryRequest(string Name, string? Description, string? Icon = null, string? Color = null);

/// <summary>
/// Request to change a personal category. Whatever is left out is removed
/// </summary>
public record UpdateCategoryRequest(string Name, string? Description, string? Icon = null, string? Color = null);
