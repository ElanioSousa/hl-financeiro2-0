using FluentValidation;
using HLFinance.Domain.Enums;

namespace HLFinance.Application.Tenants;

public sealed record CreateTenantRequest(
    string LegalName,
    string TradeName,
    string Document,
    string? Phone,
    string? Email,
    string? Address,
    string? City,
    string? State,
    string? ZipCode);

public sealed record UpdateTenantRequest(
    string LegalName,
    string TradeName,
    string Document,
    string? Phone,
    string? Email,
    string? Address,
    string? City,
    string? State,
    string? ZipCode,
    string Currency,
    string Timezone);

public sealed record TenantDetailDto(
    Guid Id,
    string LegalName,
    string TradeName,
    string Document,
    string? Phone,
    string? Email,
    string? Address,
    string? City,
    string? State,
    string? ZipCode,
    string Currency,
    string Timezone,
    TenantRole CurrentUserRole);

public sealed record TenantMemberDto(
    Guid UserId,
    string FullName,
    string Email,
    TenantRole Role,
    bool IsActive);

public sealed record AddTenantMemberRequest(string Email, TenantRole Role);

public sealed record UpdateTenantMemberRequest(TenantRole Role, bool IsActive);

public sealed class CreateTenantRequestValidator : AbstractValidator<CreateTenantRequest>
{
    public CreateTenantRequestValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().WithMessage("Razão social / nome empresarial é obrigatório.").MaximumLength(200);
        RuleFor(x => x.TradeName).NotEmpty().WithMessage("Nome fantasia é obrigatório.").MaximumLength(200);
        RuleFor(x => x.Document).NotEmpty().WithMessage("CNPJ ou CPF é obrigatório.").MaximumLength(20);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).MaximumLength(200);
        RuleFor(x => x.State).MaximumLength(2);
    }
}

public sealed class UpdateTenantRequestValidator : AbstractValidator<UpdateTenantRequest>
{
    public UpdateTenantRequestValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TradeName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Document).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).MaximumLength(200);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.Timezone).NotEmpty().MaximumLength(64);
        RuleFor(x => x.State).MaximumLength(2);
    }
}

public sealed class AddTenantMemberRequestValidator : AbstractValidator<AddTenantMemberRequest>
{
    public AddTenantMemberRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Role).IsInEnum();
    }
}
