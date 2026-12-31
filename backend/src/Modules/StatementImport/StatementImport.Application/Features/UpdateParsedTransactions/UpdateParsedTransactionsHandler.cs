using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Application.DTOs;
using StatementImport.Application.Services;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Features.UpdateParsedTransactions;

public sealed class UpdateParsedTransactionsHandler
{
    private readonly IStatementUploadRepository _repository;
    private readonly ICategoryAccessService _categoryAccess;
    private readonly IStatementImportUnitOfWork _unitOfWork;
    private readonly StatementReview _review;

    public UpdateParsedTransactionsHandler(
        IStatementUploadRepository repository,
        ICategoryAccessService categoryAccess,
        IStatementImportUnitOfWork unitOfWork,
        StatementReview review)
    {
        _repository = repository;
        _categoryAccess = categoryAccess;
        _unitOfWork = unitOfWork;
        _review = review;
    }

    public async Task<Result<StatementUploadDto>> Handle(
        UpdateParsedTransactionsCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var upload = await _repository.GetByIdWithTransactionsAsync(command.UploadId, cancellationToken);

        if (upload == null)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.UploadNotFound);

        if (upload.UserId != userId)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.NotAuthorized);

        foreach (var categoryId in command.Updates.Select(u => u.Edit.CategoryId).OfType<Guid>().Distinct())
        {
            if (!await _categoryAccess.CanUseAsync(userId, categoryId, cancellationToken))
                return Result.Failure<StatementUploadDto>(CategoryErrors.NotAvailable);
        }

        foreach (var update in command.Updates)
        {
            var result = upload.EditTransaction(update.ParsedTransactionId, update.Edit);
            if (result.IsFailure)
                return Result.Failure<StatementUploadDto>(result.Error);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(await _review.ToDtoAsync(upload, cancellationToken));
    }
}
