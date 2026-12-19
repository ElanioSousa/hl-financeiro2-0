using FluentValidation;
using HLFinance.Domain.Enums;

namespace HLFinance.Application.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string? CompanyLegalName = null,
    string? CompanyTradeName = null,
    string? CompanyDocument = null);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string NewPassword);

public sealed record TenantSummaryDto(
    Guid Id,
    string LegalName,
    string TradeName,
    string Document,
    TenantRole Role);

public sealed record UserProfileDto(
    Guid Id,
    string FullName,
    string Email,
    IReadOnlyList<TenantSummaryDto> Tenants);

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    UserProfileDto User);

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Nome completo é obrigatório.")
            .MaximumLength(150);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-mail é obrigatório.")
            .EmailAddress().WithMessage("E-mail inválido.")
            .MaximumLength(200);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Senha é obrigatória.")
            .MinimumLength(8).WithMessage("A senha deve ter no mínimo 8 caracteres.");

        When(x => !string.IsNullOrWhiteSpace(x.CompanyLegalName), () =>
        {
            RuleFor(x => x.CompanyLegalName!).MaximumLength(200);
            RuleFor(x => x.CompanyDocument)
                .NotEmpty().WithMessage("CPF ou CNPJ da empresa é obrigatório.")
                .MaximumLength(20);
        });
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("Token de recuperação é obrigatório.");
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8).WithMessage("A nova senha deve ter no mínimo 8 caracteres.");
    }
}
