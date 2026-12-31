using SpendBear.SharedKernel;
using Spending.Domain.Events;
using StatementImport.Domain.Repositories;

namespace StatementImport.Infrastructure.Services;

/// <summary>Keeps an open import from adding transactions to a category that no longer exists.</summary>
public sealed class CategoryDeletedEventHandler : IEventHandler<CategoryDeletedEvent>
{
    private readonly IStatementUploadRepository _repository;

    public CategoryDeletedEventHandler(IStatementUploadRepository repository)
    {
        _repository = repository;
    }

    public Task Handle(CategoryDeletedEvent @event, CancellationToken cancellationToken = default)
        => _repository.ReplaceCategoryAsync(@event.UserId, @event.CategoryId, @event.ReplacementId, cancellationToken);
}
