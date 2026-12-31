using FluentAssertions;
using Moq;
using SpendBear.SharedKernel;
using StatementImport.Application.Abstractions;
using StatementImport.Application.Features.UploadStatement;
using StatementImport.Application.Services;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Enums;
using StatementImport.Domain.Repositories;

namespace StatementImport.Application.Tests.Features;

public class UploadStatementHandlerTests
{
    private readonly Mock<IStatementUploadRepository> _repository = new();
    private readonly Mock<IPdfTextExtractor> _pdf = new();
    private readonly UploadStatementHandler _handler;

    public UploadStatementHandlerTests()
    {
        _handler = new UploadStatementHandler(
            _repository.Object,
            new Mock<IStatementImportUnitOfWork>().Object,
            _pdf.Object,
            new StatementReview(new Mock<ITransactionReadService>().Object));
    }

    [Fact]
    public async Task ReadablePdf_IsQueuedWithItsText()
    {
        StatementUpload? saved = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<StatementUpload>(), default))
            .Callback((StatementUpload upload, CancellationToken _) => saved = upload);

        var result = await UploadAsync(Result.Success("LUNCH\0 5.00"));

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(ImportStatus.Parsing);
        saved!.StatementText.Should().Be("LUNCH 5.00");
    }

    [Fact]
    public async Task UnreadablePdf_IsRefused_AndNotStored()
        => await ShouldBeRefusedAsync(Result.Failure<string>(StatementImportErrors.PdfHasNoText), StatementImportErrors.PdfHasNoText);

    [Fact]
    public async Task HugeStatement_IsRefused_AndNotStored()
        => await ShouldBeRefusedAsync(
            Result.Success(new string('x', UploadStatementHandler.MaxTextLength + 1)), StatementImportErrors.StatementTooLong);

    private async Task ShouldBeRefusedAsync(Result<string> text, Error error)
    {
        var result = await UploadAsync(text);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
        _repository.Verify(r => r.AddAsync(It.IsAny<StatementUpload>(), default), Times.Never);
    }

    private Task<Result<StatementImport.Application.DTOs.StatementUploadDto>> UploadAsync(Result<string> text)
    {
        _pdf.Setup(p => p.ExtractTextAsync(It.IsAny<Stream>(), default)).ReturnsAsync(text);
        return _handler.Handle(new UploadStatementCommand(new MemoryStream(), "statement.pdf"), Guid.NewGuid());
    }
}
