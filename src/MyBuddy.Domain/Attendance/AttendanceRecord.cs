using MyBuddy.Domain.Employees;

namespace MyBuddy.Domain.Attendance;

public enum AttendanceStatus
{
    Present,
    Absent,
    Leave,
    Holiday
}

public sealed class AttendanceRecord
{
    private AttendanceRecord() { }

    public AttendanceRecord(
        Guid id,
        Guid tenantId,
        Guid employeeId,
        DateOnly workDate,
        AttendanceStatus status,
        DateTimeOffset? checkInAtUtc,
        DateTimeOffset? checkOutAtUtc,
        string? note,
        string createdBy)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("An attendance record ID is required.", nameof(id));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant is required.", nameof(tenantId));
        if (employeeId == Guid.Empty)
            throw new ArgumentException("An employee is required.", nameof(employeeId));

        Id = id;
        TenantId = tenantId;
        EmployeeId = employeeId;
        WorkDate = workDate;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        CreatedBy = ValidateActor(createdBy);
        SetAttendance(status, checkInAtUtc, checkOutAtUtc, note);
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;
    public DateOnly WorkDate { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public DateTimeOffset? CheckInAtUtc { get; private set; }
    public DateTimeOffset? CheckOutAtUtc { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = null!;
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public string? UpdatedBy { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void Update(
        AttendanceStatus status,
        DateTimeOffset? checkInAtUtc,
        DateTimeOffset? checkOutAtUtc,
        string? note,
        string updatedBy)
    {
        var actor = ValidateActor(updatedBy);
        SetAttendance(status, checkInAtUtc, checkOutAtUtc, note);
        UpdatedBy = actor;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private void SetAttendance(
        AttendanceStatus status,
        DateTimeOffset? checkInAtUtc,
        DateTimeOffset? checkOutAtUtc,
        string? note)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        if (status != AttendanceStatus.Present && (checkInAtUtc.HasValue || checkOutAtUtc.HasValue))
            throw new ArgumentException("Check-in and check-out times are only valid for present attendance.", nameof(status));

        if (checkOutAtUtc.HasValue && !checkInAtUtc.HasValue)
            throw new ArgumentException("A check-out time requires a check-in time.", nameof(checkOutAtUtc));

        var checkInUtc = checkInAtUtc?.ToUniversalTime();
        var checkOutUtc = checkOutAtUtc?.ToUniversalTime();
        if (checkInUtc.HasValue && checkOutUtc <= checkInUtc)
            throw new ArgumentException("Check-out must be later than check-in.", nameof(checkOutAtUtc));

        var validatedNote = note?.Trim();
        if (validatedNote is { Length: > 500 })
            throw new ArgumentException("A note must be at most 500 characters.", nameof(note));

        Status = status;
        CheckInAtUtc = checkInUtc;
        CheckOutAtUtc = checkOutUtc;
        Note = string.IsNullOrEmpty(validatedNote) ? null : validatedNote;
    }

    private static string ValidateActor(string value)
    {
        var actor = value?.Trim();
        if (string.IsNullOrEmpty(actor) || actor.Length > 128)
            throw new ArgumentException("An actor of at most 128 characters is required.", nameof(value));
        return actor;
    }
}
