using System;

namespace NoTMS.Tenants.Domain.Entities;

public class Tenant(
    Guid id,
    string name,
    string domain,
    DateTime createdAt,
    UserProjection createdBy)
{
    public Guid Id { get; } = id;

    public string Name { get; set; } = name;

    public string Domain { get; set; } = domain;

    public DateTime CreatedAt { get; } = createdAt;

    public Guid CreatedById { get; } = createdBy.Id;

    public UserProjection CreatedBy { get; } = createdBy;
}
