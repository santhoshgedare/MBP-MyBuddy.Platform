using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MyBuddy.Application.Employees;

namespace MyBuddy.Infrastructure.Employees;

public sealed class LocalEmployeeDocumentStorage : IEmployeeDocumentStorage
{
    private readonly string _rootDirectory;

    public LocalEmployeeDocumentStorage(IConfiguration configuration, IHostEnvironment environment)
    {
        var configuredPath = configuration["EmployeeDocuments:StoragePath"];
        _rootDirectory = Path.GetFullPath(
            string.IsNullOrWhiteSpace(configuredPath)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "employee-documents")
                : configuredPath);
    }

    public async Task<string> SaveAsync(
        Guid tenantId,
        Guid employeeId,
        string extension,
        ReadOnlyMemory<byte> content,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty || employeeId == Guid.Empty)
            throw new ArgumentException("Tenant and employee IDs are required.");
        if (extension is not (".pdf" or ".png" or ".jpg"))
            throw new ArgumentException("The document extension is not allowed.", nameof(extension));

        var storageKey = $"{tenantId:N}/{employeeId:N}/{Guid.NewGuid():N}{extension}";
        var path = ResolvePath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.WriteThrough);
        await file.WriteAsync(content, cancellationToken);
        return storageKey;
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream file = new FileStream(
            ResolvePath(storageKey),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(file);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(ResolvePath(storageKey));
        return Task.CompletedTask;
    }

    private string ResolvePath(string storageKey)
    {
        var segments = storageKey.Split('/');
        if (segments.Length != 3 ||
            !Guid.TryParseExact(segments[0], "N", out _) ||
            !Guid.TryParseExact(segments[1], "N", out _) ||
            !Path.GetFileName(segments[2]).Equals(segments[2], StringComparison.Ordinal) ||
            !(segments[2].EndsWith(".pdf", StringComparison.Ordinal) ||
              segments[2].EndsWith(".png", StringComparison.Ordinal) ||
              segments[2].EndsWith(".jpg", StringComparison.Ordinal)))
            throw new InvalidDataException("The document storage key is invalid.");

        var rootWithSeparator = _rootDirectory + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(_rootDirectory, segments[0], segments[1], segments[2]));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!path.StartsWith(rootWithSeparator, comparison))
            throw new InvalidDataException("The document storage key is outside the configured storage directory.");
        return path;
    }
}
