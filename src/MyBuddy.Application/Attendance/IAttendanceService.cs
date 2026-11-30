namespace MyBuddy.Application.Attendance;

public interface IAttendanceService
{
    Task<AttendanceResult<AttendanceDto>> CreateAsync(
        CreateAttendanceRequest request,
        CancellationToken cancellationToken);
    Task<AttendanceResult<AttendanceDto>> UpdateAsync(
        Guid id,
        UpdateAttendanceRequest request,
        CancellationToken cancellationToken);
    Task<AttendanceResult<AttendancePageDto>> ListAsync(
        AttendanceListRequest request,
        CancellationToken cancellationToken);
}
