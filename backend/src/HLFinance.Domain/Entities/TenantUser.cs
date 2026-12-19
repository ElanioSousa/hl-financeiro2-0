using HLFinance.Domain.Common;
using HLFinance.Domain.Enums;

namespace HLFinance.Domain.Entities;

public sealed class TenantUser : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public TenantRole Role { get; set; } = TenantRole.Owner;
    public bool IsActive { get; set; } = true;
}
