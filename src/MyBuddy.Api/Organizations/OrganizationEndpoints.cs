using MyBuddy.Application.Authentication;
using MyBuddy.Application.Organizations;

namespace MyBuddy.Api.Organizations;

public static class OrganizationEndpoints
{
    public static RouteGroupBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/organization/current")
            .WithTags("Organization")
            .RequireAuthorization(MyBuddyPermissions.OrganizationRead);

        group.MapGet("/", async (
            IOrganizationService organization,
            CancellationToken cancellationToken) =>
            ToHttpResult(await organization.GetAsync(cancellationToken)));

        group.MapPut("/", async (
            UpdateOrganizationRequest request,
            IOrganizationService organization,
            CancellationToken cancellationToken) =>
            ToHttpResult(await organization.UpdateAsync(request, cancellationToken)))
            .RequireAuthorization(MyBuddyPermissions.OrganizationManage);

        group.MapGet("/members", async (
            IOrganizationService organization,
            CancellationToken cancellationToken) =>
            ToHttpResult(await organization.ListMembersAsync(cancellationToken)));

        group.MapPost("/members", async (
            AddOrganizationMemberRequest request,
            IOrganizationService organization,
            CancellationToken cancellationToken) =>
        {
            var result = await organization.AddMemberAsync(request, cancellationToken);
            return result.Succeeded
                ? Results.Created($"/api/organization/current/members/{result.Value!.MembershipId}", result.Value)
                : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.OrganizationManage);

        group.MapPut("/members/{membershipId:guid}/role", async (
            Guid membershipId,
            UpdateOrganizationMemberRoleRequest request,
            IOrganizationService organization,
            CancellationToken cancellationToken) =>
            ToHttpResult(await organization.UpdateMemberRoleAsync(membershipId, request, cancellationToken)))
            .RequireAuthorization(MyBuddyPermissions.OrganizationManage);

        group.MapDelete("/members/{membershipId:guid}", async (
            Guid membershipId,
            IOrganizationService organization,
            CancellationToken cancellationToken) =>
        {
            var result = await organization.DeactivateMemberAsync(membershipId, cancellationToken);
            return result.Succeeded ? Results.NoContent() : ToHttpResult(result);
        })
        .RequireAuthorization(MyBuddyPermissions.OrganizationManage);

        return group;
    }

    private static IResult ToHttpResult<T>(OrganizationResult<T> result)
    {
        if (result.Succeeded)
            return Results.Ok(result.Value);
        if (result.Failure == OrganizationFailure.Unauthorized)
            return Results.Unauthorized();
        if (result.Failure == OrganizationFailure.NotFound)
            return Results.NotFound();
        if (result.Failure == OrganizationFailure.LastAdministrator)
            return Results.Conflict(new
            {
                errors = new Dictionary<string, string[]>
                {
                    ["membership"] = ["The company must retain at least one active administrator."]
                }
            });
        if (result.Failure == OrganizationFailure.Conflict)
            return Results.Conflict(new { errors = result.Errors });
        if (result.Errors is not null)
            return Results.ValidationProblem(new Dictionary<string, string[]>(result.Errors));
        return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
