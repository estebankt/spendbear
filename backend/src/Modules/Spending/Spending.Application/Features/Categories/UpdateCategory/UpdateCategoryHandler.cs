using SpendBear.SharedKernel;
using Spending.Application.Abstractions;
using Spending.Application.Features.Categories.CreateCategory;
using Spending.Domain.Repositories;

namespace Spending.Application.Features.Categories.UpdateCategory;

public sealed record UpdateCategoryCommand(Guid Id, string Name, string? Description, string? Icon, string? Color);

public sealed class UpdateCategoryHandler
{
    private readonly ICategoryRepository _categories;
    private readonly ISpendingUnitOfWork _unitOfWork;

    public UpdateCategoryHandler(ICategoryRepository categories, ISpendingUnitOfWork unitOfWork)
    {
        _categories = categories;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CategoryDto>> Handle(UpdateCategoryCommand command, Guid userId, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(command.Id, cancellationToken);
        if (category is null || category.IsSystemCategory || category.UserId != userId)
            return Result.Failure<CategoryDto>(CategoryErrors.NotAvailable);

        // Its own name is always fine, even if a built-in category got the same one later
        var keepsName = string.Equals(category.Name, command.Name?.Trim(), StringComparison.OrdinalIgnoreCase);

        var result = category.Update(command.Name!, command.Description, command.Icon, command.Color);
        if (result.IsFailure)
            return Result.Failure<CategoryDto>(result.Error);

        if (!keepsName && await _categories.IsNameTakenAsync(command.Name!, userId, command.Id, cancellationToken))
            return Result.Failure<CategoryDto>(CategoryNameErrors.Taken(command.Name!));

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(CategoryDto.FromEntity(category));
    }
}
