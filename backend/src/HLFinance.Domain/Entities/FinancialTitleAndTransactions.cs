using HLFinance.Domain.Common;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;

namespace HLFinance.Domain.Entities;

public sealed class FinancialTitle : TenantEntity
{
    public TitleType TitleType { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? ContactId { get; set; }
    public Contact? Contact { get; set; }
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public Guid? DefaultAccountId { get; set; }
    public FinancialAccount? DefaultAccount { get; set; }

    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public TitleStatus Status { get; set; } = TitleStatus.Pending;

    public Guid? InstallmentGroupId { get; set; }
    public int InstallmentNumber { get; set; } = 1;
    public int InstallmentTotal { get; set; } = 1;

    public Guid? RecurrenceRuleId { get; set; }
    public RecurrenceRule? RecurrenceRule { get; set; }

    public string? Notes { get; set; }
    public DateTimeOffset? CanceledAt { get; set; }
    public Guid? CanceledBy { get; set; }

    public ICollection<TitleSettlement> Settlements { get; set; } = [];

    public decimal RemainingAmount => Amount - PaidAmount;

    public void RegisterSettlement(decimal settlementAmount, DateOnly today)
    {
        if (Status == TitleStatus.Canceled)
            throw new DomainException("Não é possível baixar um título cancelado.", "title_canceled");

        if (settlementAmount <= 0)
            throw new DomainException("O valor da baixa deve ser maior que zero.", "invalid_settlement_amount");

        if (settlementAmount > RemainingAmount)
            throw new DomainException($"Valor da baixa ({settlementAmount:N2}) excede o saldo pendente ({RemainingAmount:N2}).", "settlement_exceeds_balance");

        PaidAmount += settlementAmount;
        RecalculateStatus(today);
    }

    public void ReverseSettlement(decimal settlementAmount, DateOnly today)
    {
        if (settlementAmount <= 0 || settlementAmount > PaidAmount)
            throw new DomainException("Valor de estorno inválido para o título.", "invalid_reversal_amount");

        PaidAmount -= settlementAmount;
        RecalculateStatus(today);
    }

    public void RecalculateStatus(DateOnly today)
    {
        if (Status == TitleStatus.Canceled)
            return;

        if (PaidAmount >= Amount)
        {
            Status = TitleStatus.Paid;
        }
        else if (PaidAmount > 0)
        {
            Status = TitleStatus.PartiallyPaid;
        }
        else
        {
            Status = DueDate < today ? TitleStatus.Overdue : TitleStatus.Pending;
        }
    }
}

public sealed class TitleSettlement : TenantEntity
{
    public Guid TitleId { get; set; }
    public FinancialTitle Title { get; set; } = null!;

    public Guid FinancialAccountId { get; set; }
    public FinancialAccount FinancialAccount { get; set; } = null!;

    public decimal Amount { get; set; }
    public DateOnly SettlementDate { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? Notes { get; set; }

    public bool IsReversed { get; set; }
    public DateTimeOffset? ReversedAt { get; set; }
    public Guid? ReversedBy { get; set; }
    public string? ReversalReason { get; set; }
    public Guid? CreatedBy { get; set; }
}

public sealed class FinancialTransaction : TenantEntity
{
    public Guid FinancialAccountId { get; set; }
    public FinancialAccount FinancialAccount { get; set; } = null!;

    public TransactionType TransactionType { get; set; }
    public TransactionOrigin OriginType { get; set; }
    public Guid OriginId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly TransactionDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? TransferGroupId { get; set; }
    public Guid? CreatedBy { get; set; }
}

public sealed class IdempotencyRecord : TenantEntity
{
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public int ResponseStatus { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
}
