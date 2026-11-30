using MyBuddy.Domain.Organizations;

namespace MyBuddy.Application.Organizations;

public sealed record UpdateOrganizationRequest(string Name);
public sealed record AddOrganizationMemberRequest(string Email, TenantRole Role);
public sealed record UpdateOrganizationMemberRoleRequest(TenantRole Role);

public sealed record OrganizationDto(
    Guid Id,
    string Name,
    string Slug,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record OrganizationMemberDto(
    Guid MembershipId,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    TenantRole Role,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record OrganizationMemberIdentity(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName);

public enum MembershipMutationResult
{
    Success,
    NotFound,
    LastAdministrator,
    Conflict
}

public enum OrganizationFailure
{
    Unauthorized,
    NotFound,
    Validation,
    Conflict,
    LastAdministrator
}

public sealed record OrganizationResult<T>(
    bool Succeeded,
    T? Value = default,
    OrganizationFailure? Failure = null,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static OrganizationResult<T> Success(T value) => new(true, value);
    public static OrganizationResult<T> Unauthorized() => new(false, default, OrganizationFailure.Unauthorized);
    public static OrganizationResult<T> NotFound() => new(false, default, OrganizationFailure.NotFound);
    public static OrganizationResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(false, default, OrganizationFailure.Validation, errors);
    public static OrganizationResult<T> Conflict(string field, string message) =>
        new(false, default, OrganizationFailure.Conflict, new Dictionary<string, string[]> { [field] = [message] });
    public static OrganizationResult<T> LastAdministrator() =>
        new(false, default, OrganizationFailure.LastAdministrator);
}

public interface IOrganizationService
{
    Task<OrganizationResult<OrganizationDto>> GetAsync(CancellationToken cancellationToken);
    Task<OrganizationResult<OrganizationDto>> UpdateAsync(
        UpdateOrganizationRequest request,
        CancellationToken cancellationToken);
    Task<OrganizationResult<IReadOnlyList<OrganizationMemberDto>>> ListMembersAsync(
        CancellationToken cancellationToken);
    Task<OrganizationResult<OrganizationMemberDto>> AddMemberAsync(
        AddOrganizationMemberRequest request,
        CancellationToken cancellationToken);
    Task<OrganizationResult<OrganizationMemberDto>> UpdateMemberRoleAsync(
        Guid membershipId,
        UpdateOrganizationMemberRoleRequest request,
        CancellationToken cancellationToken);
    Task<OrganizationResult<bool>> DeactivateMemberAsync(Guid membershipId, CancellationToken cancellationToken);
}

public interface IOrganizationRepository
{
    Task<MyBuddy.Domain.Organizations.Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<OrganizationMemberIdentity?> FindUserByEmailAsync(string email, CancellationToken cancellationToken);
    Task<MyBuddy.Domain.Organizations.TenantMembership?> FindMembershipAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);
    Task<OrganizationMemberDto?> FindMemberAsync(
        Guid tenantId,
        Guid membershipId,
        CancellationToken cancellationToken);
    Task<OrganizationMemberDto?> FindMemberByUserAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<OrganizationMemberDto>> ListMembersAsync(
        Guid tenantId,
        CancellationToken cancellationToken);
    Task<bool> AddMembershipAsync(
        MyBuddy.Domain.Organizations.TenantMembership membership,
        CancellationToken cancellationToken);
    Task<MembershipMutationResult> ChangeMembershipAsync(
        Guid tenantId,
        Guid membershipId,
        TenantRole? role,
        bool deactivate,
        string actorId,
        CancellationToken cancellationToken);
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken);
}
