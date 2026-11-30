namespace MyBuddy.Domain.Employees;

public sealed class EmployeeDocument
{
    private EmployeeDocument() { }

    public EmployeeDocument(
        Guid tenantId,
        Guid employeeId,
        string storageKey,
        string fileName,
        string contentType,
        long length,
        string uploadedBy)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant is required.", nameof(tenantId));
        if (employeeId == Guid.Empty)
            throw new ArgumentException("An employee is required.", nameof(employeeId));
        if (length <= 0)
            throw new ArgumentOutOfRangeException(nameof(length));

        Id = Guid.NewGuid();
        TenantId = tenantId;
        EmployeeId = employeeId;
        StorageKey = Validate(storageKey, 256, nameof(storageKey));
        FileName = Validate(fileName, 255, nameof(fileName));
        ContentType = Validate(contentType, 100, nameof(contentType));
        Length = length;
        UploadedAtUtc = DateTimeOffset.UtcNow;
        UploadedBy = Validate(uploadedBy, 128, nameof(uploadedBy));
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long Length { get; private set; }
    public DateTimeOffset UploadedAtUtc { get; private set; }
    public string UploadedBy { get; private set; } = null!;

    private static string Validate(string value, int maxLength, string parameterName)
    {
        var validated = value?.Trim();
        if (string.IsNullOrWhiteSpace(validated) || validated.Length > maxLength)
            throw new ArgumentException($"A value of at most {maxLength} characters is required.", parameterName);
        return validated;
    }
}
