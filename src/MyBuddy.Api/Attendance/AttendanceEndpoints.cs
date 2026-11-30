using Microsoft.AspNetCore.Mvc;
using MyBuddy.Application.Attendance;
using MyBuddy.Application.Authentication;
using MyBuddy.Domain.Attendance;

namespace MyBuddy.Api.Attendance;

public static class AttendanceEndpoints
{
    public static RouteGroupBuilder MapAttendanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/attendance").WithTags("Attendance")
            .RequireAuthorization(MyBuddyPermissions.AttendanceRead);

        group.MapGet("/", async (
            [FromQuery] DateOnly fromDate,
            [FromQuery] DateOnly toDate,
            [FromQuery] Guid? employeeId,
            [FromQuery] AttendanceStatus? status,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            IAttendanceService attendance,
            CancellationToken cancellationToken) =>
            ToHttpResult(await attendance.ListAsync(
                new AttendanceListRequest(fromDate, toDate, employeeId, status, page ?? 1, pageSize ?? 50),
                cancellationToken)));

        group.MapPost("/", async (
            CreateAttendanceRequest request,
            IAttendanceService attendance,
            CancellationToken cancellationToken) =>
        {
            var result = await attendance.CreateAsync(request, cancellationToken);
            return result.Succeeded
                ? Results.Created($"/api/attendance/{result.Value!.Id}", result.Value)
                : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.AttendanceWrite);

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateAttendanceRequest request,
            IAttendanceService attendance,
            CancellationToken cancellationToken) =>
            ToHttpResult(await attendance.UpdateAsync(id, request, cancellationToken)))
            .RequireAuthorization(MyBuddyPermissions.AttendanceWrite);

        return group;
    }

    private static IResult ToHttpResult<T>(AttendanceResult<T> result)
    {
        if (result.Succeeded)
            return Results.Ok(result.Value);
        if (result.Failure == AttendanceFailure.NotFound)
            return Results.NotFound();
        if (result.Failure == AttendanceFailure.Unauthorized)
            return Results.Unauthorized();
        if (result.Failure == AttendanceFailure.Conflict)
            return Results.Conflict(new { errors = result.Errors });
        if (result.Errors is not null)
            return Results.ValidationProblem(new Dictionary<string, string[]>(result.Errors));
        return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
