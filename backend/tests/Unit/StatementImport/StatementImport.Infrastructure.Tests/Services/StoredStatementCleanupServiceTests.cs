using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using StatementImport.Infrastructure.Services;

namespace StatementImport.Infrastructure.Tests.Services;

public sealed class StoredStatementCleanupServiceTests : IDisposable
{
    private readonly string _basePath = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(_basePath, recursive: true);

    [Fact]
    public async Task DeletesStoredStatements_AndNothingElse()
    {
        var statement = CreateFile(Guid.NewGuid().ToString(), $"{Guid.NewGuid()}.pdf");
        var otherName = CreateFile(Guid.NewGuid().ToString(), "manual.pdf");
        var otherFolder = CreateFile("templates", $"{Guid.NewGuid()}.pdf");

        await RunAsync(_basePath);

        File.Exists(statement).Should().BeFalse();
        File.Exists(otherName).Should().BeTrue();
        File.Exists(otherFolder).Should().BeTrue();
    }

    [Fact]
    public async Task WithoutTheFolder_DoesNothing()
        => await FluentActions.Awaiting(() => RunAsync(Path.Combine(_basePath, "missing"))).Should().NotThrowAsync();

    private static async Task RunAsync(string basePath)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["FileStorage:BasePath"] = basePath })
            .Build();
        using var service = new StoredStatementCleanupService(
            configuration, NullLogger<StoredStatementCleanupService>.Instance);

        await service.StartAsync(CancellationToken.None);
        await service.ExecuteTask!;
    }

    private string CreateFile(string folder, string name)
    {
        var directory = Directory.CreateDirectory(Path.Combine(_basePath, folder));
        var path = Path.Combine(directory.FullName, name);
        File.WriteAllText(path, "x");
        return path;
    }
}
