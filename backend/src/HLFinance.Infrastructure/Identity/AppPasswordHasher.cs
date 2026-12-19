using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace HLFinance.Infrastructure.Identity;

public sealed class AppPasswordHasher : IPasswordHasherService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password)
        => _hasher.HashPassword(user, password);

    public bool VerifyPassword(User user, string passwordHash, string providedPassword)
    {
        var result = _hasher.VerifyHashedPassword(user, passwordHash, providedPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
