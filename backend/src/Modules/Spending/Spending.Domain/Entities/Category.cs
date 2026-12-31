using System.Text.RegularExpressions;
using SpendBear.SharedKernel;
using Spending.Domain.Events;

namespace Spending.Domain.Entities;

public partial class Category : AggregateRoot
{
    public const int MaxPerUser = 50;

    /// <summary>Names, not values: the app has its own shade of each for light and dark.</summary>
    public static readonly string[] Colors = ["clay", "steel", "olive", "mauve", "teal", "green", "gray"];

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid UserId { get; private set; }
    public bool IsSystemCategory { get; private set; }

    /// <summary>Name of a Material Symbol. Null = the app chooses.</summary>
    public string? Icon { get; private set; }

    /// <summary>One of <see cref="Colors"/>. Null = the app chooses.</summary>
    public string? Color { get; private set; }

    private Category() { }

    private Category(string name, string? description, Guid userId, bool isSystemCategory = false)
    {
        Name = name;
        Description = description;
        UserId = userId;
        IsSystemCategory = isSystemCategory;
    }

    public static Result<Category> Create(string name, string? description, Guid userId, string? icon = null, string? color = null)
    {
        if (userId == Guid.Empty)
            return Result.Failure<Category>(new Error("Category.InvalidUser", "UserId is required."));

        var category = new Category(string.Empty, null, userId);
        var result = category.Update(name, description, icon, color);
        return result.IsSuccess ? Result.Success(category) : Result.Failure<Category>(result.Error);
    }

    public static Result<Category> CreateSystemCategory(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Category>(new Error("Category.InvalidName", "Name is required."));

        return Result.Success(new Category(name, description, Guid.Empty, isSystemCategory: true));
    }

    public Result Update(string name, string? description, string? icon, string? color)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(new Error("Category.InvalidName", "Name is required."));

        if (name.Trim().Length > 100)
            return Result.Failure(new Error("Category.InvalidName", "Category name cannot exceed 100 characters."));

        if (description?.Length > 500)
            return Result.Failure(new Error("Category.InvalidDescription", "Description cannot exceed 500 characters."));

        if (icon is not null && !IconName().IsMatch(icon))
            return Result.Failure(new Error("Category.InvalidIcon", "Choose one of the icons."));

        if (color is not null && !Colors.Contains(color))
            return Result.Failure(new Error("Category.InvalidColor", $"Color must be one of: {string.Join(", ", Colors)}."));

        Name = name.Trim();
        Description = description;
        Icon = icon;
        Color = color;
        return Result.Success();
    }

    /// <summary>Tells the other modules which category takes over, for budgets and imports that use this one.</summary>
    public void Delete(Guid replacementId) => RaiseDomainEvent(new CategoryDeletedEvent(Id, UserId, replacementId));

    [GeneratedRegex("^[a-z0-9_]{1,50}$")]
    private static partial Regex IconName();
}
