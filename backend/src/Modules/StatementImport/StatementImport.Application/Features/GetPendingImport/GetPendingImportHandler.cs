using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Application.DTOs;
using StatementImport.Application.Services;
using StatementImport.Domain.Enums;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Features.GetPendingImport;

public sealed class GetPendingImportHandler
{
    private readonly IStatementUploadRepository _repository;
    private readonly StatementReview _review;
    private readonly IParsingProgressStore _progress;

    public GetPendingImportHandler(IStatementUploadRepository repository, StatementReview review, IParsingProgressStore progress)
    {
        _repository = repository;
        _review = review;
        _progress = progress;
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

        var dto = await _review.ToDtoAsync(upload, cancellationToken);
        if (upload.Status == ImportStatus.Parsing && await _progress.GetAsync(upload.Id, cancellationToken) is { } progress)
            dto = dto with { Progress = new ParsingProgressDto(progress.TransactionsFound, progress.Percent) };

        return Result.Success(dto);
    }
}
