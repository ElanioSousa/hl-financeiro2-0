using FluentValidation;
using HLFinance.Domain.Enums;

namespace HLFinance.Application.Titles;

public sealed record TitleSettlementDto(
    Guid Id,
    Guid FinancialAccountId,
    string FinancialAccountName,
    decimal Amount,
    DateOnly SettlementDate,
    PaymentMethod PaymentMethod,
    string? Notes,
    bool IsReversed,
    DateTimeOffset? ReversedAt,
    string? ReversalReason,
    DateTimeOffset CreatedAt);

public sealed record FinancialTitleDto(
    Guid Id,
    TitleType TitleType,
    string Description,
    Guid? ContactId,
    string? ContactName,
    Guid CategoryId,
    string CategoryName,
    Guid? DefaultAccountId,
    decimal Amount,
    decimal PaidAmount,
    decimal RemainingAmount,
    DateOnly IssueDate,
    DateOnly DueDate,
    TitleStatus Status,
    Guid? InstallmentGroupId,
    int InstallmentNumber,
    int InstallmentTotal,
    Guid? RecurrenceRuleId,
    string? Notes,
    IReadOnlyList<TitleSettlementDto> Settlements);

public sealed record CreateTitleRequest(
    string Description,
    Guid? ContactId,
    Guid CategoryId,
    Guid? DefaultAccountId,
    decimal Amount,
    DateOnly IssueDate,
    DateOnly DueDate,
    int Installments = 1,
    RecurrenceFrequency? RecurrenceFrequency = null,
    int? RecurrenceOccurrences = null,
    string? Notes = null);

public sealed record UpdateTitleRequest(
    string Description,
    Guid? ContactId,
    Guid CategoryId,
    Guid? DefaultAccountId,
    decimal Amount,
    DateOnly IssueDate,
    DateOnly DueDate,
    string? Notes);

public sealed record SettleTitleRequest(
    Guid FinancialAccountId,
    decimal Amount,
    DateOnly SettlementDate,
    PaymentMethod PaymentMethod,
    string? Notes);

public sealed record ReverseSettlementRequest(string Reason);

public sealed record TitleFilterRequest(
    TitleStatus? Status = null,
    DateOnly? StartDueDate = null,
    DateOnly? EndDueDate = null,
    Guid? CategoryId = null,
    Guid? ContactId = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed class CreateTitleValidator : AbstractValidator<CreateTitleRequest>
{
    public CreateTitleValidator()
    {
        RuleFor(x => x.Description).NotEmpty().WithMessage("Descrição é obrigatória.").MaximumLength(250);
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Categoria é obrigatória.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Valor deve ser maior que zero.");
        RuleFor(x => x.Installments).InclusiveBetween(1, 120).WithMessage("Parcelamento deve ser entre 1 e 120 parcelas.");
        RuleFor(x => x.RecurrenceOccurrences)
            .InclusiveBetween(2, 60)
            .When(x => x.RecurrenceFrequency.HasValue && x.RecurrenceOccurrences.HasValue)
            .WithMessage("Recorrência deve gerar entre 2 e 60 ocorrências.");
        RuleFor(x => x)
            .Must(x => !(x.Installments > 1 && x.RecurrenceFrequency.HasValue))
            .WithMessage("Não é possível combinar parcelamento e recorrência simultaneamente.");
    }
}

public sealed class UpdateTitleValidator : AbstractValidator<UpdateTitleRequest>
{
    public UpdateTitleValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(250);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}

public sealed class SettleTitleValidator : AbstractValidator<SettleTitleRequest>
{
    public SettleTitleValidator()
    {
        RuleFor(x => x.FinancialAccountId).NotEmpty().WithMessage("Conta financeira é obrigatória.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Valor da baixa deve ser maior que zero.");
        RuleFor(x => x.PaymentMethod).IsInEnum();
    }
}

public sealed class ReverseSettlementValidator : AbstractValidator<ReverseSettlementRequest>
{
    public ReverseSettlementValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Motivo do estorno é obrigatório.").MaximumLength(500);
    }
}
