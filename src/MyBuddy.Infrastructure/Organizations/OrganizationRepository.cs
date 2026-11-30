using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MyBuddy.Application.Organizations;
using MyBuddy.Domain.Organizations;
using MyBuddy.Infrastructure.Identity;

namespace MyBuddy.Infrastructure.Organizations;

public sealed class OrganizationRepository(MyBuddyDbContext db) : IOrganizationRepository
{
    public Task<Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken) =>
        db.Tenants.SingleOrDefaultAsync(tenant => tenant.Id == tenantId, cancellationToken);

    public async Task<OrganizationMemberIdentity?> FindUserByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        return await db.Users
            .AsNoTracking()
            .Where(user => user.NormalizedEmail == normalizedEmail && user.EmailConfirmed)
            .Select(user => new OrganizationMemberIdentity(
                user.Id,
                user.Email!,
                user.FirstName,
                user.LastName))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<TenantMembership?> FindMembershipAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken) =>
        db.TenantMemberships.SingleOrDefaultAsync(
            membership => membership.TenantId == tenantId && membership.UserId == userId,
            cancellationToken);

    public Task<OrganizationMemberDto?> FindMemberAsync(
        Guid tenantId,
        Guid membershipId,
        CancellationToken cancellationToken) =>
        MemberProjection(tenantId)
            .Where(member => member.MembershipId == membershipId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<OrganizationMemberDto?> FindMemberByUserAsync(
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken) =>
        MemberProjection(tenantId)
            .Where(member => member.UserId == userId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<OrganizationMemberDto>> ListMembersAsync(
        Guid tenantId,
        CancellationToken cancellationToken) =>
        await MemberProjection(tenantId)
            .OrderBy(member => member.LastName)
            .ThenBy(member => member.FirstName)
            .ToArrayAsync(cancellationToken);

    public async Task<bool> AddMembershipAsync(
        TenantMembership membership,
        CancellationToken cancellationToken)
    {
        db.TenantMemberships.Add(membership);
        return await SaveChangesAsync(cancellationToken);
    }

    public async Task<MembershipMutationResult> ChangeMembershipAsync(
        Guid tenantId,
        Guid membershipId,
        TenantRole? role,
        bool deactivate,
        string actorId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var membership = await db.TenantMemberships.SingleOrDefaultAsync(
            row => row.Id == membershipId && row.TenantId == tenantId && row.IsActive,
            cancellationToken);
        if (membership is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return MembershipMutationResult.NotFound;
        }

        var removesLastAdministrator =
            membership.Role == TenantRole.Administrator &&
            (deactivate || role != TenantRole.Administrator);
        if (removesLastAdministrator)
        {
            var administratorCount = await db.TenantMemberships.CountAsync(
                row => row.TenantId == tenantId && row.IsActive && row.Role == TenantRole.Administrator,
                cancellationToken);
            if (administratorCount <= 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                return MembershipMutationResult.LastAdministrator;
            }
        }

        if (deactivate)
            membership.Deactivate(actorId);
        else
            membership.ChangeRole(role!.Value, actorId);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return MembershipMutationResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return MembershipMutationResult.Conflict;
        }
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

    private IQueryable<OrganizationMemberDto> MemberProjection(Guid tenantId) =>
        from membership in db.TenantMemberships.AsNoTracking()
        join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
        where membership.TenantId == tenantId
        select new OrganizationMemberDto(
            membership.Id,
            user.Id,
            user.Email!,
            user.FirstName,
            user.LastName,
            membership.Role,
            membership.IsActive,
            membership.CreatedAtUtc,
            membership.UpdatedAtUtc);
}
