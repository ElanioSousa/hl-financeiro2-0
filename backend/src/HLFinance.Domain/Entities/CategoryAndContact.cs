using HLFinance.Domain.Common;
using HLFinance.Domain.Enums;

namespace HLFinance.Domain.Entities;

public sealed class Category : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public CategoryType Type { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Contact : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Document { get; set; }
    public ContactType ContactType { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class RecurrenceRule : TenantEntity
{
    public TitleType TitleType { get; set; }
    public RecurrenceFrequency Frequency { get; set; }
    public int IntervalCount { get; set; } = 1;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public DateOnly NextRunDate { get; set; }
    public bool IsActive { get; set; } = true;
}
