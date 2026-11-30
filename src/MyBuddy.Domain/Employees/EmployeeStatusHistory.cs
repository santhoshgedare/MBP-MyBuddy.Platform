namespace MyBuddy.Domain.Employees;

public sealed class EmployeeStatusHistory
{
    private EmployeeStatusHistory() { }

    public EmployeeStatusHistory(
        Guid tenantId,
        Guid employeeId,
        EmployeeStatus? previousStatus,
        EmployeeStatus newStatus,
        string reason,
        string changedBy)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant is required.", nameof(tenantId));
        if (employeeId == Guid.Empty)
            throw new ArgumentException("An employee is required.", nameof(employeeId));
        if (!Enum.IsDefined(newStatus))
            throw new ArgumentOutOfRangeException(nameof(newStatus));
        if (previousStatus.HasValue && !Enum.IsDefined(previousStatus.Value))
            throw new ArgumentOutOfRangeException(nameof(previousStatus));

        Id = Guid.NewGuid();
        TenantId = tenantId;
        EmployeeId = employeeId;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        Reason = Validate(reason, 500, nameof(reason));
        ChangedBy = Validate(changedBy, 128, nameof(changedBy));
        ChangedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public EmployeeStatus? PreviousStatus { get; private set; }
    public EmployeeStatus NewStatus { get; private set; }
    public string Reason { get; private set; } = null!;
    public DateTimeOffset ChangedAtUtc { get; private set; }
    public string ChangedBy { get; private set; } = null!;

    private static string Validate(string value, int maxLength, string parameterName)
    {
        var validated = value?.Trim();
        if (string.IsNullOrWhiteSpace(validated) || validated.Length > maxLength)
            throw new ArgumentException($"A value of at most {maxLength} characters is required.", parameterName);
        return validated;
    }
}
