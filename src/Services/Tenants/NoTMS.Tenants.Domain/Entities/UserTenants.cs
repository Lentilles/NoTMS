using System;

namespace NoTMS.Tenants.Domain.Entities;

public class UserTenants(
    Guid id,
    UserProjection user,
    Tenant tenant)
{
    public Guid Id { get; } = id;

    public Guid UserId { get; } = user.Id;

    public UserProjection User { get; } = user;

    public Guid TenantId { get; } = tenant.Id;

    public Tenant Tenant { get; } = tenant;
}
