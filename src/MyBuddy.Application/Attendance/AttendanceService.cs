using FluentValidation;
using FluentValidation.Results;
using MyBuddy.Application.Security;
using MyBuddy.Domain.Attendance;

namespace MyBuddy.Application.Attendance;

public sealed class AttendanceService(
    IAttendanceRepository repository,
    ICurrentTenantContext tenantContext,
    IValidator<AttendanceListRequest> listValidator) : IAttendanceService
{
    public async Task<AttendanceResult<AttendanceDto>> CreateAsync(
        CreateAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out var tenantId, out var actorId))
            return AttendanceResult<AttendanceDto>.Unauthorized();

        if (request.EmployeeId == Guid.Empty)
            return AttendanceResult<AttendanceDto>.Invalid(
                new Dictionary<string, string[]> { ["employeeId"] = ["Select an employee."] });

        if (!await repository.EmployeeExistsAsync(request.EmployeeId, cancellationToken))
            return AttendanceResult<AttendanceDto>.NotFound();

        AttendanceRecord record;
        try
        {
            record = new AttendanceRecord(
                Guid.NewGuid(),
                tenantId,
                request.EmployeeId,
                request.WorkDate,
                request.Status,
                request.CheckInAtUtc,
                request.CheckOutAtUtc,
                request.Note,
                actorId);
        }
        catch (ArgumentException exception)
        {
            return AttendanceResult<AttendanceDto>.Invalid(
                new Dictionary<string, string[]> { ["attendance"] = [exception.Message] });
        }

        await repository.AddAsync(record, cancellationToken);
        if (!await repository.SaveChangesAsync(cancellationToken))
            return AttendanceResult<AttendanceDto>.Conflict(
                "attendance",
                "An attendance record already exists for this employee and date, or the record changed.");

        var created = await repository.FindAsync(record.Id, cancellationToken);
        return created is null
            ? AttendanceResult<AttendanceDto>.NotFound()
            : AttendanceResult<AttendanceDto>.Success(ToDto(created));
    }

    public async Task<AttendanceResult<AttendanceDto>> UpdateAsync(
        Guid id,
        UpdateAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out _, out var actorId))
            return AttendanceResult<AttendanceDto>.Unauthorized();

        var record = await repository.FindAsync(id, cancellationToken);
        if (record is null)
            return AttendanceResult<AttendanceDto>.NotFound();

        try
        {
            record.Update(
                request.Status,
                request.CheckInAtUtc,
                request.CheckOutAtUtc,
                request.Note,
                actorId);
        }
        catch (ArgumentException exception)
        {
            return AttendanceResult<AttendanceDto>.Invalid(
                new Dictionary<string, string[]> { ["attendance"] = [exception.Message] });
        }

        if (!await repository.SaveChangesAsync(cancellationToken))
            return AttendanceResult<AttendanceDto>.Conflict(
                "attendance",
                "The attendance record changed while you were editing. Reload and try again.");

        var updated = await repository.FindAsync(id, cancellationToken);
        return updated is null
            ? AttendanceResult<AttendanceDto>.NotFound()
            : AttendanceResult<AttendanceDto>.Success(ToDto(updated));
    }

    public async Task<AttendanceResult<AttendancePageDto>> ListAsync(
        AttendanceListRequest request,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.TenantId.HasValue)
            return AttendanceResult<AttendancePageDto>.Unauthorized();

        var validation = await listValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return AttendanceResult<AttendancePageDto>.Invalid(ToValidationErrors(validation));

        var skip = checked((request.Page - 1) * request.PageSize);
        var (items, totalCount, summary) = await repository.ListAsync(request, skip, cancellationToken);
        return AttendanceResult<AttendancePageDto>.Success(
            new AttendancePageDto(items.Select(ToDto).ToArray(), request.Page, request.PageSize, totalCount, summary));
    }

    private bool TryGetTenant(out Guid tenantId, out string actorId)
    {
        tenantId = tenantContext.TenantId ?? Guid.Empty;
        actorId = tenantContext.UserId?.ToString() ?? string.Empty;
        return tenantId != Guid.Empty && actorId.Length > 0;
    }

    private static Dictionary<string, string[]> ToValidationErrors(ValidationResult validation) =>
        validation.Errors
            .GroupBy(error => char.ToLowerInvariant(error.PropertyName[0]) + error.PropertyName[1..])
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

    private static AttendanceDto ToDto(AttendanceRecord record) =>
        new(
            record.Id,
            record.EmployeeId,
            record.Employee.EmployeeNumber,
            $"{record.Employee.FirstName} {record.Employee.LastName}",
            record.Employee.Department,
            record.WorkDate,
            record.Status,
            record.CheckInAtUtc,
            record.CheckOutAtUtc,
            record.Note,
            record.CreatedAtUtc,
            record.CreatedBy,
            record.UpdatedAtUtc,
            record.UpdatedBy);
}
