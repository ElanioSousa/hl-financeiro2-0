using System.Globalization;
using System.Text;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Application.FinancialAccounts;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Reports;

public sealed record CashFlowPointDto(
    DateOnly Date,
    decimal Inflows,
    decimal Outflows,
    decimal NetFlow);

public sealed record DashboardSummaryDto(
    decimal AvailableBalance,
    decimal RealizedIncome,
    decimal RealizedExpense,
    decimal PeriodResult,
    decimal PredictedIncome,
    decimal PredictedExpense,
    decimal PayablePendingTotal,
    decimal ReceivablePendingTotal,
    decimal OverduePayableTotal,
    decimal OverdueReceivableTotal,
    IReadOnlyList<CashFlowPointDto> CashFlowSeries,
    IReadOnlyList<TransactionDto> RecentTransactions);

public sealed record CategoryReportItemDto(
    Guid CategoryId,
    string CategoryName,
    CategoryType Type,
    decimal PredictedAmount,
    decimal RealizedAmount);

public sealed record PendingTitleReportItemDto(
    Guid Id,
    TitleType TitleType,
    string Description,
    string? ContactName,
    string CategoryName,
    DateOnly DueDate,
    decimal Amount,
    decimal PaidAmount,
    decimal RemainingAmount,
    bool IsOverdue);

public sealed record IncomeStatementDto(
    DateOnly StartDate,
    DateOnly EndDate,
    decimal AccrualIncome,
    decimal AccrualExpense,
    decimal AccrualResult,
    decimal CashIncome,
    decimal CashExpense,
    decimal CashResult);

public sealed class DashboardAndReportsService
{
    private readonly IAppDbContext _db;
    private readonly IDateTimeProvider _dateTime;

    public DashboardAndReportsService(IAppDbContext db, IDateTimeProvider dateTime)
    {
        _db = db;
        _dateTime = dateTime;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken ct)
    {
        var today = _dateTime.TodayBrazil;

        var availableBalance = await _db.FinancialAccounts
            .AsNoTracking()
            .Where(a => a.IsActive)
            .SumAsync(a => a.CurrentBalance, ct);

        var activeSettlementsInPeriod = await _db.TitleSettlements
            .AsNoTracking()
            .Include(s => s.Title)
            .Where(s => !s.IsReversed && s.SettlementDate >= startDate && s.SettlementDate <= endDate)
            .ToListAsync(ct);

        var realizedIncome = activeSettlementsInPeriod
            .Where(s => s.Title.TitleType == TitleType.Receivable)
            .Sum(s => s.Amount);

        var realizedExpense = activeSettlementsInPeriod
            .Where(s => s.Title.TitleType == TitleType.Payable)
            .Sum(s => s.Amount);

        var openTitles = await _db.FinancialTitles
            .AsNoTracking()
            .Where(t => t.Status != TitleStatus.Canceled && t.Status != TitleStatus.Paid)
            .ToListAsync(ct);

        var predictedIncome = openTitles
            .Where(t => t.TitleType == TitleType.Receivable && t.DueDate >= startDate && t.DueDate <= endDate)
            .Sum(t => t.RemainingAmount);

        var predictedExpense = openTitles
            .Where(t => t.TitleType == TitleType.Payable && t.DueDate >= startDate && t.DueDate <= endDate)
            .Sum(t => t.RemainingAmount);

        var payablePendingTotal = openTitles
            .Where(t => t.TitleType == TitleType.Payable)
            .Sum(t => t.RemainingAmount);

        var receivablePendingTotal = openTitles
            .Where(t => t.TitleType == TitleType.Receivable)
            .Sum(t => t.RemainingAmount);

        var overduePayableTotal = openTitles
            .Where(t => t.TitleType == TitleType.Payable && t.DueDate < today)
            .Sum(t => t.RemainingAmount);

        var overdueReceivableTotal = openTitles
            .Where(t => t.TitleType == TitleType.Receivable && t.DueDate < today)
            .Sum(t => t.RemainingAmount);

        var periodTransactions = await _db.FinancialTransactions
            .AsNoTracking()
            .Include(t => t.FinancialAccount)
            .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate)
            .Where(t => t.OriginType != TransactionOrigin.TransferIn && t.OriginType != TransactionOrigin.TransferOut)
            .ToListAsync(ct);

        var cashFlowSeries = periodTransactions
            .GroupBy(t => t.TransactionDate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var inflows = g.Where(x => x.TransactionType == TransactionType.Inflow).Sum(x => x.Amount);
                var outflows = g.Where(x => x.TransactionType == TransactionType.Outflow).Sum(x => x.Amount);
                return new CashFlowPointDto(g.Key, inflows, outflows, inflows - outflows);
            })
            .ToList();

        var recentTransactions = await _db.FinancialTransactions
            .AsNoTracking()
            .Include(t => t.FinancialAccount)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(10)
            .Select(t => new TransactionDto(
                t.Id,
                t.FinancialAccountId,
                t.FinancialAccount.Name,
                t.TransactionType,
                t.OriginType,
                t.OriginId,
                t.Amount,
                t.TransactionDate,
                t.Description,
                t.TransferGroupId,
                t.CreatedAt))
            .ToListAsync(ct);

        return new DashboardSummaryDto(
            availableBalance,
            realizedIncome,
            realizedExpense,
            realizedIncome - realizedExpense,
            predictedIncome,
            predictedExpense,
            payablePendingTotal,
            receivablePendingTotal,
            overduePayableTotal,
            overdueReceivableTotal,
            cashFlowSeries,
            recentTransactions);
    }

    public async Task<IReadOnlyList<CashFlowPointDto>> GetCashFlowAsync(
        DateOnly startDate,
        DateOnly endDate,
        string mode,
        CancellationToken ct)
    {
        if (string.Equals(mode, "projected", StringComparison.OrdinalIgnoreCase))
        {
            var openTitles = await _db.FinancialTitles
                .AsNoTracking()
                .Where(t => t.Status != TitleStatus.Canceled && t.Status != TitleStatus.Paid)
                .Where(t => t.DueDate >= startDate && t.DueDate <= endDate)
                .ToListAsync(ct);

            return openTitles
                .GroupBy(t => t.DueDate)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var inflows = g.Where(x => x.TitleType == TitleType.Receivable).Sum(x => x.RemainingAmount);
                    var outflows = g.Where(x => x.TitleType == TitleType.Payable).Sum(x => x.RemainingAmount);
                    return new CashFlowPointDto(g.Key, inflows, outflows, inflows - outflows);
                })
                .ToList();
        }

        var txs = await _db.FinancialTransactions
            .AsNoTracking()
            .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate)
            .Where(t => t.OriginType != TransactionOrigin.TransferIn && t.OriginType != TransactionOrigin.TransferOut)
            .ToListAsync(ct);

        return txs
            .GroupBy(t => t.TransactionDate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var inflows = g.Where(x => x.TransactionType == TransactionType.Inflow).Sum(x => x.Amount);
                var outflows = g.Where(x => x.TransactionType == TransactionType.Outflow).Sum(x => x.Amount);
                return new CashFlowPointDto(g.Key, inflows, outflows, inflows - outflows);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<CategoryReportItemDto>> GetByCategoryAsync(
        DateOnly startDate,
        DateOnly endDate,
        CategoryType? type,
        CancellationToken ct)
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .Where(c => !type.HasValue || c.Type == type.Value)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

        var titles = await _db.FinancialTitles
            .AsNoTracking()
            .Where(t => t.Status != TitleStatus.Canceled && t.DueDate >= startDate && t.DueDate <= endDate)
            .ToListAsync(ct);

        var settlements = await _db.TitleSettlements
            .AsNoTracking()
            .Include(s => s.Title)
            .Where(s => !s.IsReversed && s.SettlementDate >= startDate && s.SettlementDate <= endDate)
            .ToListAsync(ct);

        return categories.Select(c =>
        {
            var predicted = titles.Where(t => t.CategoryId == c.Id).Sum(t => t.Amount);
            var realized = settlements.Where(s => s.Title.CategoryId == c.Id).Sum(s => s.Amount);
            return new CategoryReportItemDto(c.Id, c.Name, c.Type, predicted, realized);
        })
        .Where(r => r.PredictedAmount > 0 || r.RealizedAmount > 0)
        .ToList();
    }

    public async Task<IReadOnlyList<PendingTitleReportItemDto>> GetPendingTitlesAsync(
        bool onlyOverdue,
        CancellationToken ct)
    {
        var today = _dateTime.TodayBrazil;

        var query = _db.FinancialTitles
            .AsNoTracking()
            .Include(t => t.Contact)
            .Include(t => t.Category)
            .Where(t => t.Status != TitleStatus.Canceled && t.Status != TitleStatus.Paid);

        if (onlyOverdue)
            query = query.Where(t => t.DueDate < today);

        var items = await query
            .OrderBy(t => t.DueDate)
            .ToListAsync(ct);

        return items.Select(t => new PendingTitleReportItemDto(
            t.Id,
            t.TitleType,
            t.Description,
            t.Contact?.Name,
            t.Category.Name,
            t.DueDate,
            t.Amount,
            t.PaidAmount,
            t.RemainingAmount,
            t.DueDate < today)).ToList();
    }

    public async Task<IncomeStatementDto> GetIncomeStatementAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken ct)
    {
        var titlesInPeriod = await _db.FinancialTitles
            .AsNoTracking()
            .Where(t => t.Status != TitleStatus.Canceled && t.IssueDate >= startDate && t.IssueDate <= endDate)
            .ToListAsync(ct);

        var accrualIncome = titlesInPeriod.Where(t => t.TitleType == TitleType.Receivable).Sum(t => t.Amount);
        var accrualExpense = titlesInPeriod.Where(t => t.TitleType == TitleType.Payable).Sum(t => t.Amount);

        var settlementsInPeriod = await _db.TitleSettlements
            .AsNoTracking()
            .Include(s => s.Title)
            .Where(s => !s.IsReversed && s.SettlementDate >= startDate && s.SettlementDate <= endDate)
            .ToListAsync(ct);

        var cashIncome = settlementsInPeriod.Where(s => s.Title.TitleType == TitleType.Receivable).Sum(s => s.Amount);
        var cashExpense = settlementsInPeriod.Where(s => s.Title.TitleType == TitleType.Payable).Sum(s => s.Amount);

        return new IncomeStatementDto(
            startDate,
            endDate,
            accrualIncome,
            accrualExpense,
            accrualIncome - accrualExpense,
            cashIncome,
            cashExpense,
            cashIncome - cashExpense);
    }

    public async Task<byte[]> ExportCashFlowCsvAsync(DateOnly startDate, DateOnly endDate, string mode, CancellationToken ct)
    {
        var points = await GetCashFlowAsync(startDate, endDate, mode, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Data;Entradas;Saidas;SaldoLiquido");
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        foreach (var p in points)
        {
            sb.AppendLine($"{p.Date:dd/MM/yyyy};{p.Inflows.ToString("F2", culture)};{p.Outflows.ToString("F2", culture)};{p.NetFlow.ToString("F2", culture)}");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }
}
