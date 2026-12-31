using Spending.Domain.Entities;

namespace Spending.Application.Features.Categories.CreateCategory;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystemCategory,
    string? Icon,
    string? Color
)
{
    public static CategoryDto FromEntity(Category category) => new(
        category.Id, category.Name, category.Description, category.IsSystemCategory, category.Icon, category.Color);
}
