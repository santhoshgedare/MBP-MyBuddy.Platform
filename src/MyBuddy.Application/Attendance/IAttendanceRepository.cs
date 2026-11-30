namespace MyBuddy.Application.Attendance;

public interface IAttendanceRepository
{
    Task<bool> EmployeeExistsAsync(Guid employeeId, CancellationToken cancellationToken);
    Task<MyBuddy.Domain.Attendance.AttendanceRecord?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<(IReadOnlyList<MyBuddy.Domain.Attendance.AttendanceRecord> Items, int TotalCount, AttendanceSummaryDto Summary)> ListAsync(
        AttendanceListRequest request,
        int skip,
        CancellationToken cancellationToken);
    Task AddAsync(MyBuddy.Domain.Attendance.AttendanceRecord record, CancellationToken cancellationToken);
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken);
}
