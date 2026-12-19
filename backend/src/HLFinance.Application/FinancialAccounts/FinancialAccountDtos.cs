using FluentValidation;
using HLFinance.Domain.Enums;

namespace HLFinance.Application.FinancialAccounts;

public sealed record FinancialAccountDto(
    Guid Id,
    string Name,
    AccountType AccountType,
    string? BankName,
    string? Agency,
    string? AccountIdentifier,
    decimal InitialBalance,
    DateOnly InitialBalanceDate,
    decimal CurrentBalance,
    bool IsActive);

public sealed record CreateFinancialAccountRequest(
    string Name,
    AccountType AccountType,
    string? BankName,
    string? Agency,
    string? AccountIdentifier,
    decimal InitialBalance,
    DateOnly InitialBalanceDate);

public sealed record UpdateFinancialAccountRequest(
    string Name,
    AccountType AccountType,
    string? BankName,
    string? Agency,
    string? AccountIdentifier,
    bool IsActive);

public sealed record BalanceAdjustmentRequest(
    decimal NewBalance,
    DateOnly AdjustmentDate,
    string Reason);

public sealed record TransferRequest(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    DateOnly TransferDate,
    string Description);

public sealed record TransferResponse(
    Guid TransferGroupId,
    Guid SourceAccountId,
    decimal SourceNewBalance,
    Guid DestinationAccountId,
    decimal DestinationNewBalance,
    decimal Amount,
    DateOnly TransferDate);

public sealed record TransactionDto(
    Guid Id,
    Guid FinancialAccountId,
    string AccountName,
    TransactionType TransactionType,
    TransactionOrigin OriginType,
    Guid OriginId,
    decimal Amount,
    DateOnly TransactionDate,
    string Description,
    Guid? TransferGroupId,
    DateTimeOffset CreatedAt);

public sealed class CreateFinancialAccountValidator : AbstractValidator<CreateFinancialAccountRequest>
{
    public CreateFinancialAccountValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Nome da conta é obrigatório.").MaximumLength(150);
        RuleFor(x => x.AccountType).IsInEnum();
        RuleFor(x => x.InitialBalance).GreaterThanOrEqualTo(0).WithMessage("Saldo inicial não pode ser negativo.");
    }
}

public sealed class UpdateFinancialAccountValidator : AbstractValidator<UpdateFinancialAccountRequest>
{
    public UpdateFinancialAccountValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.AccountType).IsInEnum();
    }
}

public sealed class BalanceAdjustmentValidator : AbstractValidator<BalanceAdjustmentRequest>
{
    public BalanceAdjustmentValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Motivo do ajuste é obrigatório.").MaximumLength(300);
    }
}

public sealed class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.SourceAccountId).NotEmpty();
        RuleFor(x => x.DestinationAccountId).NotEmpty();
        RuleFor(x => x.SourceAccountId).NotEqual(x => x.DestinationAccountId)
            .WithMessage("Conta de origem e destino devem ser diferentes.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Valor da transferência deve ser maior que zero.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
    }
}
