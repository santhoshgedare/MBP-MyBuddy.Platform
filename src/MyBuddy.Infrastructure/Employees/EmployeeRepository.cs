using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MyBuddy.Application.Employees;
using MyBuddy.Domain.Employees;

namespace MyBuddy.Infrastructure.Employees;

public sealed class EmployeeRepository(MyBuddyDbContext db) : IEmployeeRepository
{
    public Task<bool> EmailExistsAsync(
        string normalizedEmail,
        Guid? excludingEmployeeId,
        CancellationToken cancellationToken)
    {
        var query = db.Employees.Where(employee => employee.NormalizedEmail == normalizedEmail);
        if (excludingEmployeeId.HasValue)
            query = query.Where(employee => employee.Id != excludingEmployeeId.Value);
        return query.AnyAsync(cancellationToken);
    }

    public Task<Employee?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Employees.SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public Task<Employee?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Employees
            .Include(employee => employee.Manager)
            .Include(employee => employee.StatusHistory)
            .SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public async Task<bool> WouldCreateManagerCycleAsync(
        Guid employeeId,
        Guid managerId,
        CancellationToken cancellationToken)
    {
        var visited = new HashSet<Guid>();
        Guid? currentManagerId = managerId;
        while (currentManagerId.HasValue)
        {
            if (currentManagerId == employeeId || !visited.Add(currentManagerId.Value))
                return true;

            currentManagerId = await db.Employees
                .Where(employee => employee.Id == currentManagerId.Value)
                .Select(employee => employee.ManagerId)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return false;
    }

    public async Task<(IReadOnlyList<Employee> Items, int TotalCount)> ListAsync(
        string? search,
        EmployeeStatus? status,
        string? department,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var query = db.Employees.AsNoTracking().Include(employee => employee.Manager).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToUpperInvariant();
            query = query.Where(employee =>
                employee.NormalizedEmail.Contains(normalizedSearch) ||
                employee.EmployeeNumber.Contains(search) ||
                employee.FirstName.Contains(search) ||
                employee.LastName.Contains(search) ||
                employee.Department.Contains(search) ||
                employee.Designation.Contains(search));
        }
        if (status.HasValue)
            query = query.Where(employee => employee.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(department))
            query = query.Where(employee => employee.Department == department);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(employee => employee.LastName)
            .ThenBy(employee => employee.FirstName)
            .ThenBy(employee => employee.Id)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task AddAsync(Employee employee, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        db.Employees.Add(employee);
        return Task.CompletedTask;
    }

    public Task<EmployeeDocument?> FindDocumentAsync(
        Guid employeeId,
        Guid documentId,
        CancellationToken cancellationToken) =>
        db.EmployeeDocuments.SingleOrDefaultAsync(
            document => document.Id == documentId && document.EmployeeId == employeeId,
            cancellationToken);

    public async Task<IReadOnlyList<EmployeeDocument>> ListDocumentsAsync(
        Guid employeeId,
        CancellationToken cancellationToken) =>
        await db.EmployeeDocuments
            .AsNoTracking()
            .Where(document => document.EmployeeId == employeeId)
            .OrderByDescending(document => document.UploadedAtUtc)
            .ToArrayAsync(cancellationToken);

    public Task AddDocumentAsync(EmployeeDocument document, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        db.EmployeeDocuments.Add(document);
        return Task.CompletedTask;
    }

    public Task DeleteDocumentAsync(EmployeeDocument document, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        db.EmployeeDocuments.Remove(document);
        return Task.CompletedTask;
    }

    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }
}
