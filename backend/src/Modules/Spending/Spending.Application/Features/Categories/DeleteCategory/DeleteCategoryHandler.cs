using SpendBear.SharedKernel;
using Spending.Application.Abstractions;
using Spending.Domain.Repositories;

namespace Spending.Application.Features.Categories.DeleteCategory;

/// <param name="MoveTo">The category that takes over the transactions, budgets and imports.</param>
public sealed record DeleteCategoryCommand(Guid Id, Guid MoveTo);

public sealed class DeleteCategoryHandler
{
    private readonly ICategoryRepository _categories;
    private readonly ITransactionRepository _transactions;
    private readonly ICategoryAccessService _categoryAccess;
    private readonly ISpendingUnitOfWork _unitOfWork;

    public DeleteCategoryHandler(
        ICategoryRepository categories,
        ITransactionRepository transactions,
        ICategoryAccessService categoryAccess,
        ISpendingUnitOfWork unitOfWork)
    {
        _categories = categories;
        _transactions = transactions;
        _categoryAccess = categoryAccess;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteCategoryCommand command, Guid userId, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(command.Id, cancellationToken);
        if (category is null || category.IsSystemCategory || category.UserId != userId)
            return Result.Failure(CategoryErrors.NotAvailable);

        if (command.MoveTo == command.Id || !await _categoryAccess.CanUseAsync(userId, command.MoveTo, cancellationToken))
            return Result.Failure(new Error("Category.InvalidReplacement", "Choose another category for its transactions."));

        // Before the transactions, so its event is handled first and budgets move along. Otherwise a
        // budget over its limit drops to zero, rises again and sends a second alert.
        category.Delete(command.MoveTo);

        // Everything is saved together, so no transaction is left without a category
        foreach (var transaction in await _transactions.GetByCategoryAsync(userId, command.Id, cancellationToken))
            transaction.MoveToCategory(command.MoveTo);

        _categories.Remove(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
