using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace StatementImport.Infrastructure.Services;

/// <summary>
/// Uploads used to leave the customer's PDF on the server's disk. Deletes the ones still there
/// at startup. Can be removed once every environment has run it.
/// </summary>
public sealed class StoredStatementCleanupService : BackgroundService
{
    private readonly string _basePath;
    private readonly ILogger<StoredStatementCleanupService> _logger;

    public StoredStatementCleanupService(IConfiguration configuration, ILogger<StoredStatementCleanupService> logger)
    {
        _basePath = configuration["FileStorage:BasePath"] ?? "./uploads/statements";
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.Run(DeleteStoredStatements, stoppingToken);

    private void DeleteStoredStatements()
    {
        try
        {
            if (!Directory.Exists(_basePath))
                return;

            // Only what the upload wrote: {user id}/{file id}.pdf
            var files = Directory.GetDirectories(_basePath)
                .Where(directory => Guid.TryParse(Path.GetFileName(directory), out _))
                .SelectMany(directory => Directory.GetFiles(directory, "*.pdf"))
                .Where(file => Guid.TryParse(Path.GetFileNameWithoutExtension(file), out _))
                .ToList();

            foreach (var file in files)
                File.Delete(file);

            if (files.Count > 0)
                _logger.LogInformation("Deleted {Count} stored statement PDFs", files.Count);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "Could not delete the stored statement PDFs");
        }
    }
}
