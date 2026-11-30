namespace MyBuddy.Domain.Employees;

public enum EmploymentType
{
    FullTime,
    PartTime,
    Contract,
    Intern
}

public enum EmployeeStatus
{
    Active,
    OnLeave,
    Inactive,
    Terminated
}

public sealed class Employee
{
    private readonly List<EmployeeStatusHistory> _statusHistory = [];

    private Employee() { }

    public Employee(
        Guid id,
        Guid tenantId,
        string employeeNumber,
        string firstName,
        string lastName,
        string email,
        string? phoneNumber,
        string department,
        string designation,
        Guid? managerId,
        EmploymentType employmentType,
        DateOnly hireDate,
        string createdBy)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("An employee ID is required.", nameof(id));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant is required.", nameof(tenantId));

        Id = id;
        TenantId = tenantId;
        EmployeeNumber = ValidateRequired(employeeNumber, 50, nameof(employeeNumber));
        FirstName = ValidateRequired(firstName, 100, nameof(firstName));
        LastName = ValidateRequired(lastName, 100, nameof(lastName));
        SetEmail(email);
        PhoneNumber = ValidateOptional(phoneNumber, 32, nameof(phoneNumber));
        Department = ValidateRequired(department, 100, nameof(department));
        Designation = ValidateRequired(designation, 100, nameof(designation));
        ManagerId = ValidateManagerId(managerId);
        EmploymentType = ValidateEmploymentType(employmentType);
        HireDate = hireDate;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        CreatedBy = ValidateActor(createdBy);
        Status = EmployeeStatus.Active;
        _statusHistory.Add(new EmployeeStatusHistory(
            TenantId,
            Id,
            null,
            EmployeeStatus.Active,
            "Employee created",
            CreatedBy));
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string EmployeeNumber { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string NormalizedEmail { get; private set; } = null!;
    public string? PhoneNumber { get; private set; }
    public string Department { get; private set; } = null!;
    public string Designation { get; private set; } = null!;
    public Guid? ManagerId { get; private set; }
    public Employee? Manager { get; private set; }
    public EmploymentType EmploymentType { get; private set; }
    public DateOnly HireDate { get; private set; }
    public EmployeeStatus Status { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = null!;
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public string? UpdatedBy { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<EmployeeStatusHistory> StatusHistory => _statusHistory;

    public void Update(
        string firstName,
        string lastName,
        string email,
        string? phoneNumber,
        string department,
        string designation,
        Guid? managerId,
        EmploymentType employmentType,
        DateOnly hireDate,
        string updatedBy)
    {
        var actor = ValidateActor(updatedBy);
        var validatedManagerId = ValidateManagerId(managerId);
        if (validatedManagerId == Id)
            throw new ArgumentException("An employee cannot report to themselves.", nameof(managerId));

        FirstName = ValidateRequired(firstName, 100, nameof(firstName));
        LastName = ValidateRequired(lastName, 100, nameof(lastName));
        SetEmail(email);
        PhoneNumber = ValidateOptional(phoneNumber, 32, nameof(phoneNumber));
        Department = ValidateRequired(department, 100, nameof(department));
        Designation = ValidateRequired(designation, 100, nameof(designation));
        ManagerId = validatedManagerId;
        EmploymentType = ValidateEmploymentType(employmentType);
        HireDate = hireDate;
        UpdatedBy = actor;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public EmployeeStatusHistory ChangeStatus(EmployeeStatus status, string reason, string changedBy)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));
        if (status == Status)
            throw new ArgumentException("The employee already has this status.", nameof(status));

        var actor = ValidateActor(changedBy);
        var history = new EmployeeStatusHistory(TenantId, Id, Status, status, reason, actor);
        Status = status;
        UpdatedBy = actor;
        UpdatedAtUtc = history.ChangedAtUtc;
        _statusHistory.Add(history);
        return history;
    }

    public void SoftDelete(string deletedBy)
    {
        if (IsDeleted)
            return;

        UpdatedBy = ValidateActor(deletedBy);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        IsDeleted = true;
    }

    private void SetEmail(string value)
    {
        Email = ValidateRequired(value, 256, nameof(value));
        NormalizedEmail = Email.ToUpperInvariant();
    }

    private static Guid? ValidateManagerId(Guid? value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("A manager ID must be a non-empty identifier.", nameof(value));
        return value;
    }

    private static EmploymentType ValidateEmploymentType(EmploymentType value)
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(value));
        return value;
    }

    private static string ValidateRequired(string value, int maxLength, string parameterName)
    {
        var validated = value?.Trim();
        if (string.IsNullOrWhiteSpace(validated) || validated.Length > maxLength)
            throw new ArgumentException($"A value of at most {maxLength} characters is required.", parameterName);
        return validated;
    }

    private static string? ValidateOptional(string? value, int maxLength, string parameterName)
    {
        var validated = value?.Trim();
        if (validated is { Length: > 0 } && validated.Length > maxLength)
            throw new ArgumentException($"A value of at most {maxLength} characters is required.", parameterName);
        return string.IsNullOrEmpty(validated) ? null : validated;
    }

    private static string ValidateActor(string value)
    {
        var actor = value?.Trim();
        if (string.IsNullOrEmpty(actor) || actor.Length > 128)
            throw new ArgumentException("An actor of at most 128 characters is required.", nameof(value));
        return actor;
    }
}
