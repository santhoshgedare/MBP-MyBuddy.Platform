using FluentValidation;

namespace MyBuddy.Application.Attendance;

public sealed class AttendanceListRequestValidator : AbstractValidator<AttendanceListRequest>
{
    public AttendanceListRequestValidator()
    {
        RuleFor(request => request.FromDate)
            .LessThanOrEqualTo(request => request.ToDate)
            .WithMessage("The start date must be on or before the end date.");
        RuleFor(request => request.ToDate.DayNumber - request.FromDate.DayNumber)
            .LessThanOrEqualTo(30)
            .WithMessage("Attendance date ranges cannot exceed 31 days.");
        RuleFor(request => request.EmployeeId)
            .Must(employeeId => employeeId is null || employeeId != Guid.Empty)
            .WithMessage("Select a valid employee.");
        RuleFor(request => request.Status)
            .Must(status => status is null || Enum.IsDefined(status.Value))
            .WithMessage("Select a valid attendance status.");
        RuleFor(request => request.Page).InclusiveBetween(1, 100_000);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
    }
}
