using HLFinance.Domain.Common;

namespace HLFinance.Domain.Entities;

public sealed class PasswordResetToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }

    public bool IsValid => UsedAt is null && ExpiresAt > DateTimeOffset.UtcNow;
}
