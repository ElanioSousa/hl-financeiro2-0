using HLFinance.Domain.Enums;
using HLFinance.Domain.Interfaces;

namespace HLFinance.Infrastructure.Services;

public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public TenantRole? Role { get; private set; }
    public bool HasTenant => TenantId.HasValue && TenantId.Value != Guid.Empty;

    public void SetUser(Guid userId)
    {
        UserId = userId;
    }

    public void SetTenant(Guid tenantId, TenantRole? role = null)
    {
        TenantId = tenantId;
        Role = role;
    }

    public void Clear()
    {
        TenantId = null;
        UserId = null;
        Role = null;
    }
}
