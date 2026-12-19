using HLFinance.Domain.Common;

namespace HLFinance.Domain.Entities;

public sealed class Tenant : BaseEntity
{
    public string LegalName { get; set; } = string.Empty;
    public string TradeName { get; set; } = string.Empty;
    public string Document { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Timezone { get; set; } = "America/Fortaleza";
    public bool IsActive { get; set; } = true;

    public ICollection<TenantUser> TenantUsers { get; set; } = [];
}
