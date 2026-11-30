using MyBuddy.Domain.Attendance;

namespace MyBuddy.Application.Attendance;

public sealed record CreateAttendanceRequest(
    Guid EmployeeId,
    DateOnly WorkDate,
    AttendanceStatus Status,
    DateTimeOffset? CheckInAtUtc,
    DateTimeOffset? CheckOutAtUtc,
    string? Note);

public sealed record UpdateAttendanceRequest(
    AttendanceStatus Status,
    DateTimeOffset? CheckInAtUtc,
    DateTimeOffset? CheckOutAtUtc,
    string? Note);

public sealed record AttendanceListRequest(
    DateOnly FromDate,
    DateOnly ToDate,
    Guid? EmployeeId,
    AttendanceStatus? Status,
    int Page,
    int PageSize);

public sealed record AttendanceDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNumber,
    string EmployeeName,
    string Department,
    DateOnly WorkDate,
    AttendanceStatus Status,
    DateTimeOffset? CheckInAtUtc,
    DateTimeOffset? CheckOutAtUtc,
    string? Note,
    DateTimeOffset CreatedAtUtc,
    string CreatedBy,
    DateTimeOffset? UpdatedAtUtc,
    string? UpdatedBy);

public sealed record AttendanceSummaryDto(
    int TotalRecords,
    int Present,
    int Absent,
    int Leave,
    int Holiday);

public sealed record AttendancePageDto(
    IReadOnlyList<AttendanceDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    AttendanceSummaryDto Summary);

public enum AttendanceFailure
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized
}

public sealed record AttendanceResult<T>(
    bool Succeeded,
    T? Value = default,
    AttendanceFailure? Failure = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static AttendanceResult<T> Success(T value) => new(true, value);
    public static AttendanceResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(false, default, AttendanceFailure.Validation, errors);
    public static AttendanceResult<T> NotFound() => new(false, default, AttendanceFailure.NotFound);
    public static AttendanceResult<T> Conflict(string field, string message) =>
        new(false, default, AttendanceFailure.Conflict, new Dictionary<string, string[]> { [field] = [message] });
    public static AttendanceResult<T> Unauthorized() => new(false, default, AttendanceFailure.Unauthorized);
}

