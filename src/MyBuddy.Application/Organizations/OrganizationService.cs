using FluentValidation;
using FluentValidation.Results;
using MyBuddy.Application.Security;
using MyBuddy.Domain.Organizations;

namespace MyBuddy.Application.Organizations;

public sealed class OrganizationService(
    IOrganizationRepository repository,
    ICurrentTenantContext tenantContext,
    IValidator<UpdateOrganizationRequest> updateValidator,
    IValidator<AddOrganizationMemberRequest> addMemberValidator,
    IValidator<UpdateOrganizationMemberRoleRequest> changeRoleValidator) : IOrganizationService
{
    public async Task<OrganizationResult<OrganizationDto>> GetAsync(CancellationToken cancellationToken)
    {
        if (!TryGetContext(out var tenantId, out _))
            return OrganizationResult<OrganizationDto>.Unauthorized();

        var tenant = await repository.FindTenantAsync(tenantId, cancellationToken);
        return tenant is null
            ? OrganizationResult<OrganizationDto>.NotFound()
            : OrganizationResult<OrganizationDto>.Success(ToDto(tenant));
    }

    public async Task<OrganizationResult<OrganizationDto>> UpdateAsync(
        UpdateOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetContext(out var tenantId, out var actorId))
            return OrganizationResult<OrganizationDto>.Unauthorized();

        var validation = await updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return OrganizationResult<OrganizationDto>.Invalid(ToValidationErrors(validation));

        var tenant = await repository.FindTenantAsync(tenantId, cancellationToken);
        if (tenant is null)
            return OrganizationResult<OrganizationDto>.NotFound();

        try
        {
            tenant.Rename(request.Name, actorId);
        }
        catch (ArgumentException exception)
        {
            return OrganizationResult<OrganizationDto>.Invalid(
                new Dictionary<string, string[]> { ["name"] = [exception.Message] });
        }

        if (!await repository.SaveChangesAsync(cancellationToken))
            return OrganizationResult<OrganizationDto>.Conflict(
                "organization",
                "The organization changed while you were editing. Reload and try again.");

        return OrganizationResult<OrganizationDto>.Success(ToDto(tenant));
    }

    public async Task<OrganizationResult<IReadOnlyList<OrganizationMemberDto>>> ListMembersAsync(
        CancellationToken cancellationToken)
    {
        if (!TryGetContext(out var tenantId, out _))
            return OrganizationResult<IReadOnlyList<OrganizationMemberDto>>.Unauthorized();

        return OrganizationResult<IReadOnlyList<OrganizationMemberDto>>.Success(
            await repository.ListMembersAsync(tenantId, cancellationToken));
    }

    public async Task<OrganizationResult<OrganizationMemberDto>> AddMemberAsync(
        AddOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetContext(out var tenantId, out var actorId))
            return OrganizationResult<OrganizationMemberDto>.Unauthorized();

        var validation = await addMemberValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return OrganizationResult<OrganizationMemberDto>.Invalid(ToValidationErrors(validation));

        var user = await repository.FindUserByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null)
            return OrganizationResult<OrganizationMemberDto>.Invalid(
                new Dictionary<string, string[]>
                {
                    ["email"] = ["No email-verified MyBuddy account exists for this email. Verify the account before adding it to this company."]
                });

        var membership = await repository.FindMembershipAsync(tenantId, user.UserId, cancellationToken);
        if (membership is { IsActive: true })
            return OrganizationResult<OrganizationMemberDto>.Conflict(
                "email",
                "This person is already an active member of the company.");

        if (membership is not null)
        {
            membership.Activate(request.Role, actorId);
            if (!await repository.SaveChangesAsync(cancellationToken))
                return OrganizationResult<OrganizationMemberDto>.Conflict(
                    "member",
                    "The membership changed while you were editing. Reload and try again.");
        }
        else
        {
            var created = new TenantMembership(tenantId, user.UserId, request.Role, actorId);
            if (!await repository.AddMembershipAsync(created, cancellationToken))
                return OrganizationResult<OrganizationMemberDto>.Conflict(
                    "email",
                    "This person already joined the company. Refresh the member list.");
        }

        var savedMember = membership is null
            ? await repository.FindMemberByUserAsync(tenantId, user.UserId, cancellationToken)
            : await repository.FindMemberAsync(tenantId, membership.Id, cancellationToken);

        return savedMember is null
            ? OrganizationResult<OrganizationMemberDto>.NotFound()
            : OrganizationResult<OrganizationMemberDto>.Success(savedMember);
    }

    public async Task<OrganizationResult<OrganizationMemberDto>> UpdateMemberRoleAsync(
        Guid membershipId,
        UpdateOrganizationMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetContext(out var tenantId, out var actorId))
            return OrganizationResult<OrganizationMemberDto>.Unauthorized();

        var validation = await changeRoleValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return OrganizationResult<OrganizationMemberDto>.Invalid(ToValidationErrors(validation));

        var result = await repository.ChangeMembershipAsync(
            tenantId,
            membershipId,
            request.Role,
            deactivate: false,
            actorId,
            cancellationToken);
        if (result == MembershipMutationResult.NotFound)
            return OrganizationResult<OrganizationMemberDto>.NotFound();
        if (result == MembershipMutationResult.LastAdministrator)
            return OrganizationResult<OrganizationMemberDto>.LastAdministrator();
        if (result == MembershipMutationResult.Conflict)
            return OrganizationResult<OrganizationMemberDto>.Conflict(
                "member",
                "The membership changed while you were editing. Reload and try again.");

        var updated = await repository.FindMemberAsync(tenantId, membershipId, cancellationToken);
        return updated is null
            ? OrganizationResult<OrganizationMemberDto>.NotFound()
            : OrganizationResult<OrganizationMemberDto>.Success(updated);
    }

    public async Task<OrganizationResult<bool>> DeactivateMemberAsync(
        Guid membershipId,
        CancellationToken cancellationToken)
    {
        if (!TryGetContext(out var tenantId, out var actorId))
            return OrganizationResult<bool>.Unauthorized();

        var result = await repository.ChangeMembershipAsync(
            tenantId,
            membershipId,
            role: null,
            deactivate: true,
            actorId,
            cancellationToken);
        return result switch
        {
            MembershipMutationResult.Success => OrganizationResult<bool>.Success(true),
            MembershipMutationResult.NotFound => OrganizationResult<bool>.NotFound(),
            MembershipMutationResult.LastAdministrator => OrganizationResult<bool>.LastAdministrator(),
            _ => OrganizationResult<bool>.Conflict(
                "member",
                "The membership changed while you were editing. Reload and try again.")
        };
    }

    private bool TryGetContext(out Guid tenantId, out string actorId)
    {
        tenantId = tenantContext.TenantId ?? Guid.Empty;
        actorId = tenantContext.UserId?.ToString() ?? string.Empty;
        return tenantId != Guid.Empty && actorId.Length > 0;
    }

    private static OrganizationDto ToDto(Tenant tenant) =>
        new(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive, tenant.CreatedAtUtc, tenant.UpdatedAtUtc);

    private static Dictionary<string, string[]> ToValidationErrors(ValidationResult validation) =>
        validation.Errors
            .GroupBy(error => char.ToLowerInvariant(error.PropertyName[0]) + error.PropertyName[1..])
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());
}
