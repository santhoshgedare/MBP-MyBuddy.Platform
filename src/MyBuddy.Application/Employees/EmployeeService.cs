using FluentValidation;
using FluentValidation.Results;
using MyBuddy.Application.Security;
using MyBuddy.Domain.Employees;

namespace MyBuddy.Application.Employees;

public sealed class EmployeeService(
    IEmployeeRepository repository,
    ICurrentTenantContext tenantContext,
    IValidator<CreateEmployeeRequest> createValidator,
    IValidator<UpdateEmployeeRequest> updateValidator,
    IValidator<ChangeEmployeeStatusRequest> statusValidator,
    IValidator<EmployeeListRequest> listValidator) : IEmployeeService
{
    public async Task<EmployeeResult<EmployeeDto>> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out var tenantId, out var tenantSlug, out var actorId))
            return EmployeeResult<EmployeeDto>.Unauthorized();

        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return EmployeeResult<EmployeeDto>.Invalid(ToValidationErrors(validation));

        if (await repository.EmailExistsAsync(NormalizeEmail(request.Email), null, cancellationToken))
            return EmployeeResult<EmployeeDto>.Conflict("email", "An employee with this email already exists.");

        if (request.ManagerId is { } managerId &&
            !await IsValidManagerAsync(managerId, null, cancellationToken))
            return EmployeeResult<EmployeeDto>.Invalid(
                new Dictionary<string, string[]> { ["managerId"] = ["Select an active employee in this company."] });

        var id = Guid.NewGuid();
        var prefix = new string(tenantSlug.Where(char.IsLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
        if (prefix.Length == 0)
            return EmployeeResult<EmployeeDto>.Unauthorized();
        var employeeNumber = $"{prefix}-{id:N}".ToUpperInvariant();
        var employee = new Employee(
            id,
            tenantId,
            employeeNumber,
            request.FirstName,
            request.LastName,
            request.Email.Trim(),
            request.PhoneNumber,
            request.Department,
            request.Designation,
            request.ManagerId,
            request.EmploymentType,
            request.HireDate,
            actorId);

        await repository.AddAsync(employee, cancellationToken);
        if (!await repository.SaveChangesAsync(cancellationToken))
            return EmployeeResult<EmployeeDto>.Conflict("employee", "The employee could not be saved because the record changed or is not unique.");

        var created = await repository.FindWithDetailsAsync(employee.Id, cancellationToken);
        return created is null
            ? EmployeeResult<EmployeeDto>.NotFound()
            : EmployeeResult<EmployeeDto>.Success(ToDto(created));
    }

    public async Task<EmployeeResult<EmployeeDto>> UpdateAsync(
        Guid id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out _, out _, out var actorId))
            return EmployeeResult<EmployeeDto>.Unauthorized();

        var validation = await updateValidator.ValidateAsync(request, cancellationToken);
        var errors = validation.IsValid
            ? new Dictionary<string, string[]>()
            : ToValidationErrors(validation);
        if (request.ManagerId == id)
            errors["managerId"] = ["An employee cannot report to themselves."];
        if (errors.Count != 0)
            return EmployeeResult<EmployeeDto>.Invalid(errors);

        var employee = await repository.FindAsync(id, cancellationToken);
        if (employee is null)
            return EmployeeResult<EmployeeDto>.NotFound();

        if (await repository.EmailExistsAsync(NormalizeEmail(request.Email), id, cancellationToken))
            return EmployeeResult<EmployeeDto>.Conflict("email", "An employee with this email already exists.");

        if (request.ManagerId is { } managerId &&
            (!await IsValidManagerAsync(managerId, id, cancellationToken) ||
             await repository.WouldCreateManagerCycleAsync(id, managerId, cancellationToken)))
            return EmployeeResult<EmployeeDto>.Invalid(
                new Dictionary<string, string[]> { ["managerId"] = ["Select an active employee without creating a reporting cycle."] });

        try
        {
            employee.Update(
                request.FirstName,
                request.LastName,
                request.Email.Trim(),
                request.PhoneNumber,
                request.Department,
                request.Designation,
                request.ManagerId,
                request.EmploymentType,
                request.HireDate,
                actorId);
        }
        catch (ArgumentException exception)
        {
            return EmployeeResult<EmployeeDto>.Invalid(
                new Dictionary<string, string[]> { ["employee"] = [exception.Message] });
        }

        if (!await repository.SaveChangesAsync(cancellationToken))
            return EmployeeResult<EmployeeDto>.Conflict("employee", "The employee changed while you were editing. Reload and try again.");

        var updated = await repository.FindWithDetailsAsync(id, cancellationToken);
        return updated is null
            ? EmployeeResult<EmployeeDto>.NotFound()
            : EmployeeResult<EmployeeDto>.Success(ToDto(updated));
    }

    public async Task<EmployeeResult<EmployeeDto>> ChangeStatusAsync(
        Guid id,
        ChangeEmployeeStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out _, out _, out var actorId))
            return EmployeeResult<EmployeeDto>.Unauthorized();
        var validation = await statusValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return EmployeeResult<EmployeeDto>.Invalid(ToValidationErrors(validation));

        var employee = await repository.FindAsync(id, cancellationToken);
        if (employee is null)
            return EmployeeResult<EmployeeDto>.NotFound();

        try
        {
            employee.ChangeStatus(request.Status, request.Reason, actorId);
        }
        catch (ArgumentException exception)
        {
            return EmployeeResult<EmployeeDto>.Invalid(
                new Dictionary<string, string[]> { ["status"] = [exception.Message] });
        }

        if (!await repository.SaveChangesAsync(cancellationToken))
            return EmployeeResult<EmployeeDto>.Conflict("employee", "The employee changed while you were editing. Reload and try again.");

        var updated = await repository.FindWithDetailsAsync(id, cancellationToken);
        return updated is null
            ? EmployeeResult<EmployeeDto>.NotFound()
            : EmployeeResult<EmployeeDto>.Success(ToDto(updated));
    }

    public async Task<EmployeeResult<EmployeeDetailsDto>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!tenantContext.TenantId.HasValue)
            return EmployeeResult<EmployeeDetailsDto>.Unauthorized();

        var employee = await repository.FindWithDetailsAsync(id, cancellationToken);
        if (employee is null)
            return EmployeeResult<EmployeeDetailsDto>.NotFound();

        var documents = await repository.ListDocumentsAsync(id, cancellationToken);
        var details = new EmployeeDetailsDto(
            ToDto(employee),
            employee.StatusHistory
                .OrderByDescending(history => history.ChangedAtUtc)
                .Select(history => new EmployeeStatusHistoryDto(
                    history.PreviousStatus,
                    history.NewStatus,
                    history.Reason,
                    history.ChangedAtUtc,
                    history.ChangedBy))
                .ToArray(),
            documents.Select(ToDto).ToArray());
        return EmployeeResult<EmployeeDetailsDto>.Success(details);
    }

    public async Task<EmployeeResult<EmployeePageDto>> ListAsync(
        EmployeeListRequest request,
        CancellationToken cancellationToken)
    {
        if (!tenantContext.TenantId.HasValue)
            return EmployeeResult<EmployeePageDto>.Unauthorized();

        var validation = await listValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return EmployeeResult<EmployeePageDto>.Invalid(ToValidationErrors(validation));

        var skip = checked((request.Page - 1) * request.PageSize);
        var (items, totalCount) = await repository.ListAsync(
            request.Search?.Trim(),
            request.Status,
            request.Department?.Trim(),
            skip,
            request.PageSize,
            cancellationToken);
        var page = new EmployeePageDto(items.Select(ToDto).ToArray(), request.Page, request.PageSize, totalCount);
        return EmployeeResult<EmployeePageDto>.Success(page);
    }

    public async Task<EmployeeResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetTenant(out _, out _, out var actorId))
            return EmployeeResult<bool>.Unauthorized();

        var employee = await repository.FindAsync(id, cancellationToken);
        if (employee is null)
            return EmployeeResult<bool>.NotFound();

        employee.SoftDelete(actorId);
        return await repository.SaveChangesAsync(cancellationToken)
            ? EmployeeResult<bool>.Success(true)
            : EmployeeResult<bool>.Conflict("employee", "The employee changed while you were deleting it.");
    }

    private async Task<bool> IsValidManagerAsync(
        Guid managerId,
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        if (managerId == employeeId)
            return false;
        var manager = await repository.FindAsync(managerId, cancellationToken);
        return manager is not null && manager.Status == EmployeeStatus.Active;
    }

    private bool TryGetTenant(out Guid tenantId, out string tenantSlug, out string actorId)
    {
        tenantId = tenantContext.TenantId ?? Guid.Empty;
        tenantSlug = tenantContext.TenantSlug ?? string.Empty;
        actorId = tenantContext.UserId?.ToString() ?? string.Empty;
        return tenantId != Guid.Empty && actorId.Length > 0 && tenantSlug.Length > 0;
    }

    private static Dictionary<string, string[]> ToValidationErrors(ValidationResult validation)
    {
        return validation.Errors
            .GroupBy(error => char.ToLowerInvariant(error.PropertyName[0]) + error.PropertyName[1..])
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static EmployeeDto ToDto(Employee employee) =>
        new(
            employee.Id,
            employee.EmployeeNumber,
            employee.FirstName,
            employee.LastName,
            employee.Email,
            employee.PhoneNumber,
            employee.Department,
            employee.Designation,
            employee.ManagerId,
            employee.Manager is null ? null : $"{employee.Manager.FirstName} {employee.Manager.LastName}",
            employee.EmploymentType,
            employee.Status,
            employee.HireDate,
            employee.CreatedAtUtc,
            employee.UpdatedAtUtc);

    private static EmployeeDocumentDto ToDto(Domain.Employees.EmployeeDocument document) =>
        new(document.Id, document.FileName, document.ContentType, document.Length, document.UploadedAtUtc);
}
