using HLFinance.Domain.Common;
using HLFinance.Domain.Enums;

namespace HLFinance.Domain.Entities;

public sealed class FinancialAccount : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public string? BankName { get; set; }
    public string? Agency { get; set; }
    public string? AccountIdentifier { get; set; }
    public decimal InitialBalance { get; set; }
    public DateOnly InitialBalanceDate { get; set; }
    public decimal CurrentBalance { get; set; }
    public bool IsActive { get; set; } = true;
    public uint RowVersion { get; set; }

    public ICollection<FinancialTransaction> Transactions { get; set; } = [];
}
