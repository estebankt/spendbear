using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Application.DTOs;
using StatementImport.Application.Services;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Features.UploadStatement;

/// <summary>Reads the PDF's text and queues it. ParseStatementHandler does the slow part in the background.</summary>
public sealed class UploadStatementHandler
{
    // Far above any monthly statement. Keeps one upload from costing a lot at OpenAI.
    public const int MaxTextLength = 200_000;

    private readonly IStatementUploadRepository _repository;
    private readonly IStatementImportUnitOfWork _unitOfWork;
    private readonly IPdfTextExtractor _pdfExtractor;
    private readonly StatementReview _review;

    public UploadStatementHandler(
        IStatementUploadRepository repository,
        IStatementImportUnitOfWork unitOfWork,
        IPdfTextExtractor pdfExtractor,
        StatementReview review)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _pdfExtractor = pdfExtractor;
        _review = review;
    }

    public async Task<Result<StatementUploadDto>> Handle(
        UploadStatementCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // The PDF itself is never stored
        var uploadResult = StatementUpload.Create(userId, command.FileName);
        if (uploadResult.IsFailure)
            return Result.Failure<StatementUploadDto>(uploadResult.Error);

        var text = await _pdfExtractor.ExtractTextAsync(command.FileStream, cancellationToken);
        if (text.IsFailure)
            return Result.Failure<StatementUploadDto>(text.Error);

        if (text.Value.Length > MaxTextLength)
            return Result.Failure<StatementUploadDto>(StatementImportErrors.StatementTooLong);

        var upload = uploadResult.Value;
        var started = upload.StartParsing(text.Value);
        if (started.IsFailure)
            return Result.Failure<StatementUploadDto>(started.Error);

        await _repository.AddAsync(upload, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(await _review.ToDtoAsync(upload, cancellationToken));
    }
}
