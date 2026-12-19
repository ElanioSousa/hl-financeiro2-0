using HLFinance.Domain.Enums;

namespace HLFinance.Domain.Interfaces;

public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? UserId { get; }
    TenantRole? Role { get; }
    bool HasTenant { get; }
}

public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
    DateOnly TodayBrazil { get; }
}
