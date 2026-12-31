using SpendBear.SharedKernel;
using StatementImport.Application.DTOs;
using StatementImport.Application.Services;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Features.GetPendingImport;

public sealed class GetPendingImportHandler
{
    private readonly IStatementUploadRepository _repository;
    private readonly StatementReview _review;

    public GetPendingImportHandler(IStatementUploadRepository repository, StatementReview review)
    {
        _repository = repository;
        _review = review;
    }

    public async Task<Result<StatementUploadDto>> Handle(
        Guid uploadId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var upload = await _repository.GetByIdWithTransactionsAsync(uploadId, cancellationToken);

        if (upload == null)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.UploadNotFound);

        if (upload.UserId != userId)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.NotAuthorized);

        return Result.Success(await _review.ToDtoAsync(upload, cancellationToken));
    }
}
