using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MyBuddy.Application.Attendance;
using MyBuddy.Domain.Attendance;

namespace MyBuddy.Infrastructure.Attendance;

public sealed class AttendanceRepository(MyBuddyDbContext db) : IAttendanceRepository
{
    public Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken) =>
        db.Employees.AnyAsync(employee => employee.Id == employeeId, cancellationToken);

    public Task<AttendanceRecord?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.AttendanceRecords
            .Include(record => record.Employee)
            .SingleOrDefaultAsync(record => record.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<AttendanceRecord> Items, int TotalCount, AttendanceSummaryDto Summary)> ListAsync(
        AttendanceListRequest request,
        int skip,
        CancellationToken cancellationToken)
    {
        var query = db.AttendanceRecords
            .AsNoTracking()
            .Include(record => record.Employee)
            .Where(record => record.WorkDate >= request.FromDate && record.WorkDate <= request.ToDate);
        if (request.EmployeeId.HasValue)
            query = query.Where(record => record.EmployeeId == request.EmployeeId.Value);
        if (request.Status.HasValue)
            query = query.Where(record => record.Status == request.Status.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var counts = await query
            .GroupBy(record => record.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToArrayAsync(cancellationToken);
        var summary = new AttendanceSummaryDto(
            counts.Sum(item => item.Count),
            Count(AttendanceStatus.Present),
            Count(AttendanceStatus.Absent),
            Count(AttendanceStatus.Leave),
            Count(AttendanceStatus.Holiday));
        var items = await query
            .OrderByDescending(record => record.WorkDate)
            .ThenBy(record => record.Employee.LastName)
            .ThenBy(record => record.Employee.FirstName)
            .ThenBy(record => record.Id)
            .Skip(skip)
            .Take(request.PageSize)
            .ToArrayAsync(cancellationToken);
        return (items, totalCount, summary);

        int Count(AttendanceStatus status) =>
            counts.FirstOrDefault(item => item.Status == status)?.Count ?? 0;
    }

    public Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        db.AttendanceRecords.Add(record);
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
