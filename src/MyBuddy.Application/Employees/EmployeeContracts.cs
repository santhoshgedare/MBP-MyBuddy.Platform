using MyBuddy.Domain.Employees;

namespace MyBuddy.Application.Employees;

public sealed record CreateEmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Department,
    string Designation,
    Guid? ManagerId,
    EmploymentType EmploymentType,
    DateOnly HireDate);

public sealed record UpdateEmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Department,
    string Designation,
    Guid? ManagerId,
    EmploymentType EmploymentType,
    DateOnly HireDate);

public sealed record ChangeEmployeeStatusRequest(EmployeeStatus Status, string Reason);
public sealed record EmployeeListRequest(string? Search, EmployeeStatus? Status, string? Department, int Page, int PageSize);

public sealed record EmployeeDto(
    Guid Id,
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Department,
    string Designation,
    Guid? ManagerId,
    string? ManagerName,
    EmploymentType EmploymentType,
    EmployeeStatus Status,
    DateOnly HireDate,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record EmployeeStatusHistoryDto(
    EmployeeStatus? PreviousStatus,
    EmployeeStatus NewStatus,
    string Reason,
    DateTimeOffset ChangedAtUtc,
    string ChangedBy);

public sealed record EmployeeDocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long Length,
    DateTimeOffset UploadedAtUtc);

public sealed record EmployeeDetailsDto(
    EmployeeDto Employee,
    IReadOnlyList<EmployeeStatusHistoryDto> StatusHistory,
    IReadOnlyList<EmployeeDocumentDto> Documents);

public sealed record EmployeePageDto(
    IReadOnlyList<EmployeeDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record EmployeeDownload(
    Stream Content,
    string FileName,
    string ContentType);

public enum EmployeeFailure
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized
}

public sealed record EmployeeResult<T>(
    bool Succeeded,
    T? Value = default,
    EmployeeFailure? Failure = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static EmployeeResult<T> Success(T value) => new(true, value);
    public static EmployeeResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(false, default, EmployeeFailure.Validation, errors);
    public static EmployeeResult<T> NotFound() => new(false, default, EmployeeFailure.NotFound);
    public static EmployeeResult<T> Conflict(string field, string message) =>
        new(false, default, EmployeeFailure.Conflict, new Dictionary<string, string[]> { [field] = [message] });
    public static EmployeeResult<T> Unauthorized() => new(false, default, EmployeeFailure.Unauthorized);
}
