using Cfo.Cats.Domain.Entities.Administration;

namespace Cfo.Cats.Application.Features.Tenants.DTOs;

[Description("Tenants")]
public record TenantDto
{
    [Description("Tenant Id")]
    public required string Id { get; set; }

    [Description("Parent Id")]
    public string? ParentId { get; private set; }

    [Description("Tenant Name")]
    public string Name { get; set; } = null!;

    [Description("Description")]
    public string? Description { get; set; }

    public string[] Domains { get; set; } = [];

}
