using Microsoft.AspNetCore.Mvc;
using MyBuddy.Application.Authentication;
using MyBuddy.Application.Employees;
using MyBuddy.Domain.Employees;

namespace MyBuddy.Api.Employees;

public static class EmployeeEndpoints
{
    public static RouteGroupBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/employees").WithTags("Employees")
            .RequireAuthorization(MyBuddyPermissions.EmployeesRead);

        group.MapGet("/", async (
            [FromQuery] string? search,
            [FromQuery] EmployeeStatus? status,
            [FromQuery] string? department,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            IEmployeeService employees,
            CancellationToken cancellationToken) =>
        {
            var result = await employees.ListAsync(
                new EmployeeListRequest(search, status, department, page ?? 1, pageSize ?? 25),
                cancellationToken);
            return ToHttpResult(result);
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            IEmployeeService employees,
            CancellationToken cancellationToken) =>
            ToHttpResult(await employees.GetAsync(id, cancellationToken)));

        group.MapPost("/", async (
            CreateEmployeeRequest request,
            IEmployeeService employees,
            CancellationToken cancellationToken) =>
        {
            var result = await employees.CreateAsync(request, cancellationToken);
            return result.Succeeded
                ? Results.Created($"/api/employees/{result.Value!.Id}", result.Value)
                : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.EmployeesWrite);

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateEmployeeRequest request,
            IEmployeeService employees,
            CancellationToken cancellationToken) =>
            ToHttpResult(await employees.UpdateAsync(id, request, cancellationToken)))
            .RequireAuthorization(MyBuddyPermissions.EmployeesWrite);

        group.MapPut("/{id:guid}/status", async (
            Guid id,
            ChangeEmployeeStatusRequest request,
            IEmployeeService employees,
            CancellationToken cancellationToken) =>
            ToHttpResult(await employees.ChangeStatusAsync(id, request, cancellationToken)))
            .RequireAuthorization(MyBuddyPermissions.EmployeesWrite);

        group.MapDelete("/{id:guid}", async (
            Guid id,
            IEmployeeService employees,
            CancellationToken cancellationToken) =>
        {
            var result = await employees.DeleteAsync(id, cancellationToken);
            return result.Succeeded ? Results.NoContent() : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.EmployeesWrite);

        group.MapPost("/{id:guid}/documents", async (
            Guid id,
            IFormFile file,
            IEmployeeDocumentService documents,
            CancellationToken cancellationToken) =>
        {
            await using var stream = file.OpenReadStream();
            var result = await documents.UploadAsync(
                id,
                file.FileName,
                file.ContentType,
                stream,
                file.Length,
                cancellationToken);
            return result.Succeeded
                ? Results.Created($"/api/employees/{id}/documents/{result.Value!.Id}", result.Value)
                : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.EmployeesWrite)
        .WithMetadata(new RequestSizeLimitAttribute(10 * 1024 * 1024 + 64 * 1024))
        .DisableAntiforgery();

        group.MapGet("/{employeeId:guid}/documents/{documentId:guid}", async (
            Guid employeeId,
            Guid documentId,
            IEmployeeDocumentService documents,
            CancellationToken cancellationToken) =>
        {
            var result = await documents.DownloadAsync(employeeId, documentId, cancellationToken);
            return result.Succeeded
                ? Results.File(
                    result.Value!.Content,
                    result.Value.ContentType,
                    result.Value.FileName,
                    enableRangeProcessing: false)
                : ToHttpResult(result);
        });

        group.MapDelete("/{employeeId:guid}/documents/{documentId:guid}", async (
            Guid employeeId,
            Guid documentId,
            IEmployeeDocumentService documents,
            CancellationToken cancellationToken) =>
        {
            var result = await documents.DeleteAsync(employeeId, documentId, cancellationToken);
            return result.Succeeded ? Results.NoContent() : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.EmployeesWrite);

        return group;
    }

    private static IResult ToHttpResult<T>(EmployeeResult<T> result)
    {
        if (result.Succeeded)
            return Results.Ok(result.Value);
        if (result.Failure == EmployeeFailure.NotFound)
            return Results.NotFound();
        if (result.Failure == EmployeeFailure.Unauthorized)
            return Results.Unauthorized();
        if (result.Failure == EmployeeFailure.Conflict)
            return Results.Conflict(new { errors = result.Errors });
        if (result.Errors is not null)
            return Results.ValidationProblem(new Dictionary<string, string[]>(result.Errors));
        return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
