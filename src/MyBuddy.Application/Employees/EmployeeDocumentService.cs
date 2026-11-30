using MyBuddy.Application.Security;
using MyBuddy.Domain.Employees;

namespace MyBuddy.Application.Employees;

public sealed class EmployeeDocumentService(
    IEmployeeRepository repository,
    IEmployeeDocumentStorage storage,
    ICurrentTenantContext tenantContext) : IEmployeeDocumentService
{
    private const long MaximumFileLength = 10 * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, (string Extension, byte[] Signature)> AllowedTypes =
        new Dictionary<string, (string, byte[])>(StringComparer.OrdinalIgnoreCase)
        {
            ["application/pdf"] = (".pdf", "%PDF-"u8.ToArray()),
            ["image/png"] = (".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
            ["image/jpeg"] = (".jpg", [0xFF, 0xD8, 0xFF])
        };

    public async Task<EmployeeResult<EmployeeDocumentDto>> UploadAsync(
        Guid employeeId,
        string fileName,
        string contentType,
        Stream content,
        long length,
        CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out var tenantId, out var actorId))
            return EmployeeResult<EmployeeDocumentDto>.Unauthorized();
        if (length is <= 0 or > MaximumFileLength)
            return Invalid<EmployeeDocumentDto>("file", "Documents must be between 1 byte and 10 MiB.");

        var employee = await repository.FindAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeResult<EmployeeDocumentDto>.NotFound();

        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(contentType) ||
            !AllowedTypes.TryGetValue(contentType, out var fileType))
            return Invalid<EmployeeDocumentDto>("file", "Upload a PDF, PNG, or JPEG file with a matching file extension.");

        var safeFileName = Path.GetFileName(fileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(safeFileName) ||
            safeFileName.Length > 255 ||
            safeFileName.Any(char.IsControl) ||
            !string.Equals(Path.GetExtension(safeFileName), fileType.Extension, StringComparison.OrdinalIgnoreCase))
            return Invalid<EmployeeDocumentDto>("file", "Upload a PDF, PNG, or JPEG file with a matching file extension.");

        await using var buffer = new MemoryStream((int)length);
        var chunk = new byte[81920];
        long bytesReadTotal = 0;
        int bytesRead;
        while ((bytesRead = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            bytesReadTotal += bytesRead;
            if (bytesReadTotal > MaximumFileLength)
                return Invalid<EmployeeDocumentDto>("file", "Documents cannot exceed 10 MiB.");
            await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
        }

        if (bytesReadTotal != length)
            return Invalid<EmployeeDocumentDto>("file", "The uploaded file length did not match the request.");

        var bytes = buffer.ToArray();
        if (bytes.Length < fileType.Signature.Length ||
            !bytes.AsSpan(0, fileType.Signature.Length).SequenceEqual(fileType.Signature))
            return Invalid<EmployeeDocumentDto>("file", "The file content does not match its declared type.");

        var storageKey = await storage.SaveAsync(
            tenantId,
            employeeId,
            fileType.Extension,
            bytes,
            cancellationToken);
        var document = new EmployeeDocument(
            tenantId,
            employeeId,
            storageKey,
            safeFileName,
            contentType.ToLowerInvariant(),
            bytes.Length,
            actorId);

        var persisted = false;
        try
        {
            await repository.AddDocumentAsync(document, cancellationToken);
            persisted = await repository.SaveChangesAsync(cancellationToken);
            if (!persisted)
                return EmployeeResult<EmployeeDocumentDto>.Conflict(
                    "file",
                    "The document metadata could not be saved.");
            return EmployeeResult<EmployeeDocumentDto>.Success(ToDto(document));
        }
        finally
        {
            if (!persisted)
                await storage.DeleteAsync(storageKey, CancellationToken.None);
        }
    }

    public async Task<EmployeeResult<EmployeeDownload>> DownloadAsync(
        Guid employeeId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.TenantId.HasValue)
            return EmployeeResult<EmployeeDownload>.Unauthorized();

        var document = await repository.FindDocumentAsync(employeeId, documentId, cancellationToken);
        if (document is null)
            return EmployeeResult<EmployeeDownload>.NotFound();

        var stream = await storage.OpenReadAsync(document.StorageKey, cancellationToken);
        return EmployeeResult<EmployeeDownload>.Success(
            new EmployeeDownload(stream, document.FileName, document.ContentType));
    }

    public async Task<EmployeeResult<bool>> DeleteAsync(
        Guid employeeId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.TenantId.HasValue)
            return EmployeeResult<bool>.Unauthorized();

        var document = await repository.FindDocumentAsync(employeeId, documentId, cancellationToken);
        if (document is null)
            return EmployeeResult<bool>.NotFound();

        await repository.DeleteDocumentAsync(document, cancellationToken);
        if (!await repository.SaveChangesAsync(cancellationToken))
            return EmployeeResult<bool>.Conflict("document", "The document changed while you were deleting it.");

        await storage.DeleteAsync(document.StorageKey, cancellationToken);
        return EmployeeResult<bool>.Success(true);
    }

    private bool TryGetTenant(out Guid tenantId, out string actorId)
    {
        tenantId = tenantContext.TenantId ?? Guid.Empty;
        actorId = tenantContext.UserId?.ToString() ?? string.Empty;
        return tenantId != Guid.Empty && actorId.Length > 0;
    }

    private static EmployeeResult<T> Invalid<T>(string field, string message) =>
        EmployeeResult<T>.Invalid(new Dictionary<string, string[]> { [field] = [message] });

    private static EmployeeDocumentDto ToDto(EmployeeDocument document) =>
        new(document.Id, document.FileName, document.ContentType, document.Length, document.UploadedAtUtc);
}
