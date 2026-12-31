using SpendBear.SharedKernel;
using Spending.Application.Abstractions;
using Spending.Domain.Entities;
using Spending.Domain.Repositories;

namespace Spending.Application.Features.Categories.CreateCategory;

public sealed class CreateCategoryHandler
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISpendingUnitOfWork _unitOfWork;

    public CreateCategoryHandler(
        ICategoryRepository categoryRepository,
        ISpendingUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CategoryDto>> Handle(
        CreateCategoryCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var categoryResult = Category.Create(command.Name, command.Description, userId, command.Icon, command.Color);
        if (categoryResult.IsFailure)
            return Result.Failure<CategoryDto>(categoryResult.Error);

        if (await _categoryRepository.IsNameTakenAsync(command.Name, userId, cancellationToken: cancellationToken))
            return Result.Failure<CategoryDto>(CategoryNameErrors.Taken(command.Name));

        if (await _categoryRepository.CountForUserAsync(userId, cancellationToken) >= Category.MaxPerUser)
        {
            return Result.Failure<CategoryDto>(new Error(
                "Category.TooMany",
                $"You can have up to {Category.MaxPerUser} categories of your own. Delete one first."));
        }

        await _categoryRepository.AddAsync(categoryResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(CategoryDto.FromEntity(categoryResult.Value));
    }
}

public static class CategoryNameErrors
{
    public static Error Taken(string name) => new("Category.DuplicateName", $"There is already a category named '{name.Trim()}'.");
}
