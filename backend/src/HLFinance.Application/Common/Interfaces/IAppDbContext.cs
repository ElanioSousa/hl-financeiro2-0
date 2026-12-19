using HLFinance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordResetToken> PasswordResetTokens { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<TenantUser> TenantUsers { get; }
    DbSet<AuditLog> AuditLogs { get; }

    DbSet<FinancialAccount> FinancialAccounts { get; }
    DbSet<Category> Categories { get; }
    DbSet<Contact> Contacts { get; }
    DbSet<RecurrenceRule> RecurrenceRules { get; }
    DbSet<FinancialTitle> FinancialTitles { get; }
    DbSet<TitleSettlement> TitleSettlements { get; }
    DbSet<FinancialTransaction> FinancialTransactions { get; }
    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default);
}

public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateOpaqueToken();
    string HashToken(string rawToken);
    int AccessTokenMinutes { get; }
    int RefreshTokenDays { get; }
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string passwordHash, string providedPassword);
}
