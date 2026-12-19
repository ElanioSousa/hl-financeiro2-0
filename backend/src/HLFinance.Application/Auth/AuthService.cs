using FluentValidation;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Auth;

public sealed class AuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<ResetPasswordRequest> _resetValidator;

    public AuthService(
        IAppDbContext db,
        IPasswordHasherService passwordHasher,
        ITokenService tokenService,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<ResetPasswordRequest> resetValidator)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _resetValidator = resetValidator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        await _registerValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _db.Users.AnyAsync(u => u.Email == normalizedEmail, ct);
        if (exists)
            throw new DomainException("Já existe um usuário cadastrado com este e-mail.", "email_already_exists");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        _db.Users.Add(user);

        if (!string.IsNullOrWhiteSpace(request.CompanyLegalName))
        {
            var tenant = new Tenant
            {
                LegalName = request.CompanyLegalName.Trim(),
                TradeName = string.IsNullOrWhiteSpace(request.CompanyTradeName)
                    ? request.CompanyLegalName.Trim()
                    : request.CompanyTradeName.Trim(),
                Document = NormalizeDocument(request.CompanyDocument!),
                IsActive = true
            };
            _db.Tenants.Add(tenant);

            var link = new TenantUser
            {
                TenantId = tenant.Id,
                UserId = user.Id,
                Role = TenantRole.Owner,
                IsActive = true
            };
            _db.TenantUsers.Add(link);
        }

        var (accessToken, refreshToken) = CreateSessionTokens(user);
        await _db.SaveChangesAsync(ct);

        var profile = await BuildUserProfileAsync(user.Id, ct);
        return new AuthResponse(accessToken, refreshToken, _tokenService.AccessTokenMinutes * 60, profile);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await _loginValidator.ValidateAndThrowAsync(request, ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null || !user.IsActive || !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
            throw new DomainException("E-mail ou senha inválidos.", "invalid_credentials");

        var (accessToken, refreshToken) = CreateSessionTokens(user);
        await _db.SaveChangesAsync(ct);

        var profile = await BuildUserProfileAsync(user.Id, ct);
        return new AuthResponse(accessToken, refreshToken, _tokenService.AccessTokenMinutes * 60, profile);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new DomainException("Refresh token é obrigatório.", "invalid_refresh_token");

        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var stored = await _db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (stored is null || !stored.IsActive || !stored.User.IsActive)
            throw new DomainException("Sessão expirada ou inválida. Faça login novamente.", "invalid_refresh_token");

        var (accessToken, newRefreshToken) = CreateSessionTokens(stored.User);
        stored.RevokedAt = DateTimeOffset.UtcNow;
        stored.ReplacedByTokenHash = _tokenService.HashToken(newRefreshToken);

        await _db.SaveChangesAsync(ct);

        var profile = await BuildUserProfileAsync(stored.User.Id, ct);
        return new AuthResponse(accessToken, newRefreshToken, _tokenService.AccessTokenMinutes * 60, profile);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return;

        var tokenHash = _tokenService.HashToken(request.RefreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);
        if (stored is not null && stored.RevokedAt is null)
        {
            stored.RevokedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<string?> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return null;

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail && u.IsActive, ct);
        if (user is null)
            return null;

        var rawToken = _tokenService.GenerateOpaqueToken();
        var resetToken = new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashToken(rawToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30)
        };
        _db.PasswordResetTokens.Add(resetToken);
        await _db.SaveChangesAsync(ct);

        return rawToken;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        await _resetValidator.ValidateAndThrowAsync(request, ct);

        var tokenHash = _tokenService.HashToken(request.Token);
        var resetToken = await _db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        if (resetToken is null || !resetToken.IsValid || !resetToken.User.IsActive)
            throw new DomainException("Token de recuperação inválido ou expirado.", "invalid_reset_token");

        resetToken.UsedAt = DateTimeOffset.UtcNow;
        resetToken.User.PasswordHash = _passwordHasher.HashPassword(resetToken.User, request.NewPassword);

        var activeRefreshTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == resetToken.UserId && rt.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var rt in activeRefreshTokens)
        {
            rt.RevokedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct)
    {
        return await BuildUserProfileAsync(userId, ct);
    }

    private (string AccessToken, string RefreshToken) CreateSessionTokens(User user)
    {
        var accessToken = _tokenService.GenerateAccessToken(user);
        var rawRefresh = _tokenService.GenerateOpaqueToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashToken(rawRefresh),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(_tokenService.RefreshTokenDays)
        });

        return (accessToken, rawRefresh);
    }

    private async Task<UserProfileDto> BuildUserProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Usuário não encontrado.");

        var tenants = await _db.TenantUsers
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(tu => tu.UserId == userId && tu.IsActive && tu.Tenant.IsActive)
            .OrderBy(tu => tu.Tenant.TradeName)
            .Select(tu => new TenantSummaryDto(
                tu.TenantId,
                tu.Tenant.LegalName,
                tu.Tenant.TradeName,
                tu.Tenant.Document,
                tu.Role))
            .ToListAsync(ct);

        return new UserProfileDto(user.Id, user.FullName, user.Email, tenants);
    }

    private static string NormalizeDocument(string document)
        => new(document.Where(char.IsDigit).ToArray());
}
