using System;

namespace NoTMS.Tenants.Domain.Entities;

public class UserProjection(
    Guid id,
    string displayName,
    string imageUrl)
{
    public Guid Id { get; } = id;

    public string DisplayName { get; set; } = displayName;

    public string ImageUrl { get; set; } = imageUrl;
}
