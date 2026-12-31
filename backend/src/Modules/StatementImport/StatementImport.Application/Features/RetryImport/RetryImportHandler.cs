using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Application.DTOs;
using StatementImport.Application.Services;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Features.RetryImport;

public sealed class RetryImportHandler
{
    private readonly IStatementUploadRepository _repository;
    private readonly IStatementImportUnitOfWork _unitOfWork;
    private readonly StatementReview _review;

    public RetryImportHandler(
        IStatementUploadRepository repository,
        IStatementImportUnitOfWork unitOfWork,
        StatementReview review)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _review = review;
    }

    public async Task<Result<StatementUploadDto>> Handle(
        Guid uploadId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var upload = await _repository.GetByIdWithTransactionsAsync(uploadId, cancellationToken);
        if (upload is null)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.UploadNotFound);

        if (upload.UserId != userId)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.NotAuthorized);

        var retry = upload.Retry();
        if (retry.IsFailure)
            return Result.Failure<StatementUploadDto>(retry.Error);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(await _review.ToDtoAsync(upload, cancellationToken));
    }
}
