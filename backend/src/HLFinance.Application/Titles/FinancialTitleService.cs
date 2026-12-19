using System.Text.Json;
using FluentValidation;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using HLFinance.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Titles;

public sealed class FinancialTitleService
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTime;
    private readonly IValidator<CreateTitleRequest> _createValidator;
    private readonly IValidator<UpdateTitleRequest> _updateValidator;
    private readonly IValidator<SettleTitleRequest> _settleValidator;
    private readonly IValidator<ReverseSettlementRequest> _reverseValidator;

    public FinancialTitleService(
        IAppDbContext db,
        ITenantContext tenantContext,
        IDateTimeProvider dateTime,
        IValidator<CreateTitleRequest> createValidator,
        IValidator<UpdateTitleRequest> updateValidator,
        IValidator<SettleTitleRequest> settleValidator,
        IValidator<ReverseSettlementRequest> reverseValidator)
    {
        _db = db;
        _tenantContext = tenantContext;
        _dateTime = dateTime;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _settleValidator = settleValidator;
        _reverseValidator = reverseValidator;
    }

    public async Task<PagedResult<FinancialTitleDto>> ListAsync(
        TitleType titleType,
        TitleFilterRequest filter,
        CancellationToken ct)
    {
        var today = _dateTime.TodayBrazil;
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = _db.FinancialTitles
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Contact)
            .Include(t => t.Settlements)
                .ThenInclude(s => s.FinancialAccount)
            .Where(t => t.TitleType == titleType);

        if (filter.Status.HasValue)
        {
            if (filter.Status.Value == TitleStatus.Overdue)
            {
                query = query.Where(t =>
                    t.Status == TitleStatus.Overdue ||
                    ((t.Status == TitleStatus.Pending || t.Status == TitleStatus.PartiallyPaid) && t.DueDate < today));
            }
            else
            {
                query = query.Where(t => t.Status == filter.Status.Value);
            }
        }

        if (filter.StartDueDate.HasValue)
            query = query.Where(t => t.DueDate >= filter.StartDueDate.Value);
        if (filter.EndDueDate.HasValue)
            query = query.Where(t => t.DueDate <= filter.EndDueDate.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        if (filter.ContactId.HasValue)
            query = query.Where(t => t.ContactId == filter.ContactId.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(t =>
                t.Description.ToLower().Contains(term) ||
                (t.Contact != null && t.Contact.Name.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(t => t.DueDate)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var dtos = items.Select(t => MapDto(t, today)).ToList();
        return new PagedResult<FinancialTitleDto>(dtos, total, page, pageSize);
    }

    public async Task<FinancialTitleDto> GetByIdAsync(TitleType titleType, Guid id, CancellationToken ct)
    {
        var today = _dateTime.TodayBrazil;
        var title = await _db.FinancialTitles
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Contact)
            .Include(t => t.Settlements)
                .ThenInclude(s => s.FinancialAccount)
            .FirstOrDefaultAsync(t => t.Id == id && t.TitleType == titleType, ct)
            ?? throw new NotFoundException("Título financeiro não encontrado.");

        return MapDto(title, today);
    }

    public async Task<IReadOnlyList<FinancialTitleDto>> CreateAsync(
        TitleType titleType,
        CreateTitleRequest request,
        CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var expectedCategoryType = titleType == TitleType.Payable ? CategoryType.Expense : CategoryType.Income;
        var category = await _db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.IsActive, ct)
            ?? throw new NotFoundException("Categoria não encontrada ou inativa.");

        if (category.Type != expectedCategoryType)
            throw new DomainException("Tipo da categoria incompatível com o tipo de título.", "invalid_category_type");

        if (request.ContactId.HasValue)
        {
            var contactExists = await _db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value && c.IsActive, ct);
            if (!contactExists)
                throw new NotFoundException("Cliente/Fornecedor não encontrado ou inativo.");
        }

        if (request.DefaultAccountId.HasValue)
        {
            var accExists = await _db.FinancialAccounts.AnyAsync(a => a.Id == request.DefaultAccountId.Value && a.IsActive, ct);
            if (!accExists)
                throw new NotFoundException("Conta financeira padrão não encontrada ou inativa.");
        }

        var today = _dateTime.TodayBrazil;

        return await _db.ExecuteInTransactionAsync(async token =>
        {
            var created = new List<FinancialTitle>();

            if (request.RecurrenceFrequency.HasValue)
            {
                var occurrences = request.RecurrenceOccurrences ?? 12;
                var rule = new RecurrenceRule
                {
                    TitleType = titleType,
                    Frequency = request.RecurrenceFrequency.Value,
                    IntervalCount = 1,
                    StartDate = request.DueDate,
                    NextRunDate = AdvanceDate(request.DueDate, request.RecurrenceFrequency.Value, occurrences),
                    IsActive = true
                };
                _db.RecurrenceRules.Add(rule);

                for (var i = 0; i < occurrences; i++)
                {
                    var dueDate = AdvanceDate(request.DueDate, request.RecurrenceFrequency.Value, i);
                    var title = new FinancialTitle
                    {
                        TitleType = titleType,
                        Description = $"{request.Description.Trim()} ({i + 1}/{occurrences})",
                        ContactId = request.ContactId,
                        CategoryId = request.CategoryId,
                        DefaultAccountId = request.DefaultAccountId,
                        Amount = request.Amount,
                        PaidAmount = 0m,
                        IssueDate = request.IssueDate,
                        DueDate = dueDate,
                        RecurrenceRuleId = rule.Id,
                        Notes = request.Notes?.Trim()
                    };
                    title.RecalculateStatus(today);
                    created.Add(title);
                }
            }
            else if (request.Installments > 1)
            {
                var groupId = Guid.CreateVersion7();
                var amounts = SplitInstallments(request.Amount, request.Installments);

                for (var i = 0; i < request.Installments; i++)
                {
                    var dueDate = request.DueDate.AddMonths(i);
                    var title = new FinancialTitle
                    {
                        TitleType = titleType,
                        Description = $"{request.Description.Trim()} ({i + 1}/{request.Installments})",
                        ContactId = request.ContactId,
                        CategoryId = request.CategoryId,
                        DefaultAccountId = request.DefaultAccountId,
                        Amount = amounts[i],
                        PaidAmount = 0m,
                        IssueDate = request.IssueDate,
                        DueDate = dueDate,
                        InstallmentGroupId = groupId,
                        InstallmentNumber = i + 1,
                        InstallmentTotal = request.Installments,
                        Notes = request.Notes?.Trim()
                    };
                    title.RecalculateStatus(today);
                    created.Add(title);
                }
            }
            else
            {
                var title = new FinancialTitle
                {
                    TitleType = titleType,
                    Description = request.Description.Trim(),
                    ContactId = request.ContactId,
                    CategoryId = request.CategoryId,
                    DefaultAccountId = request.DefaultAccountId,
                    Amount = request.Amount,
                    PaidAmount = 0m,
                    IssueDate = request.IssueDate,
                    DueDate = request.DueDate,
                    Notes = request.Notes?.Trim()
                };
                title.RecalculateStatus(today);
                created.Add(title);
            }

            _db.FinancialTitles.AddRange(created);
            await _db.SaveChangesAsync(token);

            var ids = created.Select(c => c.Id).ToList();
            var loaded = await _db.FinancialTitles
                .AsNoTracking()
                .Include(t => t.Category)
                .Include(t => t.Contact)
                .Where(t => ids.Contains(t.Id))
                .OrderBy(t => t.DueDate)
                .ToListAsync(token);

            return loaded.Select(t => MapDto(t, today)).ToList();
        }, ct);
    }

    public async Task<FinancialTitleDto> UpdateAsync(
        TitleType titleType,
        Guid id,
        UpdateTitleRequest request,
        CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var title = await _db.FinancialTitles
            .Include(t => t.Category)
            .Include(t => t.Contact)
            .Include(t => t.Settlements)
                .ThenInclude(s => s.FinancialAccount)
            .FirstOrDefaultAsync(t => t.Id == id && t.TitleType == titleType, ct)
            ?? throw new NotFoundException("Título financeiro não encontrado.");

        if (title.Status == TitleStatus.Canceled)
            throw new DomainException("Não é possível editar um título cancelado.", "title_canceled");

        if (title.PaidAmount > 0 && request.Amount < title.PaidAmount)
            throw new DomainException("O valor total não pode ser menor que o valor já baixado.", "amount_below_paid");

        title.Description = request.Description.Trim();
        title.ContactId = request.ContactId;
        title.CategoryId = request.CategoryId;
        title.DefaultAccountId = request.DefaultAccountId;
        title.Amount = request.Amount;
        title.IssueDate = request.IssueDate;
        title.DueDate = request.DueDate;
        title.Notes = request.Notes?.Trim();
        title.RecalculateStatus(_dateTime.TodayBrazil);

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(titleType, id, ct);
    }

    public async Task<FinancialTitleDto> SettleAsync(
        TitleType titleType,
        Guid titleId,
        SettleTitleRequest request,
        string? idempotencyKey,
        CancellationToken ct)
    {
        await _settleValidator.ValidateAndThrowAsync(request, ct);

        var endpoint = $"POST /{(titleType == TitleType.Payable ? "payables" : "receivables")}/{titleId}/settlements";
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey && r.Endpoint == endpoint, ct);
            if (existing is not null)
                return JsonSerializer.Deserialize<FinancialTitleDto>(existing.ResponseBody)!;
        }

        var today = _dateTime.TodayBrazil;

        var result = await _db.ExecuteInTransactionAsync(async token =>
        {
            var title = await _db.FinancialTitles
                .Include(t => t.Category)
                .Include(t => t.Contact)
                .Include(t => t.Settlements)
                    .ThenInclude(s => s.FinancialAccount)
                .FirstOrDefaultAsync(t => t.Id == titleId && t.TitleType == titleType, token)
                ?? throw new NotFoundException("Título financeiro não encontrado.");

            var account = await _db.FinancialAccounts
                .FirstOrDefaultAsync(a => a.Id == request.FinancialAccountId && a.IsActive, token)
                ?? throw new NotFoundException("Conta financeira não encontrada ou inativa.");

            title.RegisterSettlement(request.Amount, today);

            var settlement = new TitleSettlement
            {
                TitleId = title.Id,
                FinancialAccountId = account.Id,
                Amount = request.Amount,
                SettlementDate = request.SettlementDate,
                PaymentMethod = request.PaymentMethod,
                Notes = request.Notes?.Trim(),
                CreatedBy = _tenantContext.UserId
            };
            _db.TitleSettlements.Add(settlement);

            var isPayable = titleType == TitleType.Payable;
            account.CurrentBalance += isPayable ? -request.Amount : request.Amount;

            _db.FinancialTransactions.Add(new FinancialTransaction
            {
                FinancialAccountId = account.Id,
                TransactionType = isPayable ? TransactionType.Outflow : TransactionType.Inflow,
                OriginType = isPayable ? TransactionOrigin.PayableSettlement : TransactionOrigin.ReceivableSettlement,
                OriginId = settlement.Id,
                Amount = request.Amount,
                TransactionDate = request.SettlementDate,
                Description = $"{(isPayable ? "Pagamento" : "Recebimento")}: {title.Description}",
                CreatedBy = _tenantContext.UserId
            });

            await _db.SaveChangesAsync(token);

            var dto = await GetByIdAsync(titleType, titleId, token);

            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                _db.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    Endpoint = endpoint,
                    ResponseStatus = 200,
                    ResponseBody = JsonSerializer.Serialize(dto)
                });
                await _db.SaveChangesAsync(token);
            }

            return dto;
        }, ct);

        return result;
    }

    public async Task<FinancialTitleDto> ReverseSettlementAsync(
        TitleType titleType,
        Guid titleId,
        Guid settlementId,
        ReverseSettlementRequest request,
        CancellationToken ct)
    {
        await _reverseValidator.ValidateAndThrowAsync(request, ct);
        var today = _dateTime.TodayBrazil;

        return await _db.ExecuteInTransactionAsync(async token =>
        {
            var title = await _db.FinancialTitles
                .Include(t => t.Settlements)
                .FirstOrDefaultAsync(t => t.Id == titleId && t.TitleType == titleType, token)
                ?? throw new NotFoundException("Título financeiro não encontrado.");

            var settlement = title.Settlements.FirstOrDefault(s => s.Id == settlementId)
                ?? throw new NotFoundException("Baixa não encontrada para este título.");

            if (settlement.IsReversed)
                throw new DomainException("Esta baixa já foi estornada.", "settlement_already_reversed");

            var account = await _db.FinancialAccounts
                .FirstOrDefaultAsync(a => a.Id == settlement.FinancialAccountId, token)
                ?? throw new NotFoundException("Conta financeira da baixa não encontrada.");

            settlement.IsReversed = true;
            settlement.ReversedAt = DateTimeOffset.UtcNow;
            settlement.ReversedBy = _tenantContext.UserId;
            settlement.ReversalReason = request.Reason.Trim();

            title.ReverseSettlement(settlement.Amount, today);

            var isPayable = titleType == TitleType.Payable;
            account.CurrentBalance += isPayable ? settlement.Amount : -settlement.Amount;

            _db.FinancialTransactions.Add(new FinancialTransaction
            {
                FinancialAccountId = account.Id,
                TransactionType = isPayable ? TransactionType.Inflow : TransactionType.Outflow,
                OriginType = TransactionOrigin.Reversal,
                OriginId = settlement.Id,
                Amount = settlement.Amount,
                TransactionDate = today,
                Description = $"Estorno ({request.Reason.Trim()}): {title.Description}",
                CreatedBy = _tenantContext.UserId
            });

            await _db.SaveChangesAsync(token);
            return await GetByIdAsync(titleType, titleId, token);
        }, ct);
    }

    public async Task<FinancialTitleDto> CancelAsync(TitleType titleType, Guid titleId, CancellationToken ct)
    {
        var title = await _db.FinancialTitles
            .FirstOrDefaultAsync(t => t.Id == titleId && t.TitleType == titleType, ct)
            ?? throw new NotFoundException("Título financeiro não encontrado.");

        if (title.Status == TitleStatus.Canceled)
            throw new DomainException("Este título já está cancelado.", "title_already_canceled");

        if (title.PaidAmount > 0)
            throw new DomainException("Não é possível cancelar um título com baixas ativas. Estorne as baixas primeiro.", "title_has_settlements");

        title.Status = TitleStatus.Canceled;
        title.CanceledAt = DateTimeOffset.UtcNow;
        title.CanceledBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(titleType, titleId, ct);
    }

    public static IReadOnlyList<decimal> SplitInstallments(decimal totalAmount, int count)
    {
        var baseAmount = Math.Floor(totalAmount / count * 100m) / 100m;
        var remainder = totalAmount - (baseAmount * count);
        var centsRemainder = (int)Math.Round(remainder * 100m, MidpointRounding.AwayFromZero);

        var result = new decimal[count];
        for (var i = 0; i < count; i++)
        {
            result[i] = baseAmount + (i < centsRemainder ? 0.01m : 0m);
        }
        return result;
    }

    private static DateOnly AdvanceDate(DateOnly baseDate, RecurrenceFrequency frequency, int step) => frequency switch
    {
        RecurrenceFrequency.Weekly => baseDate.AddDays(step * 7),
        RecurrenceFrequency.Monthly => baseDate.AddMonths(step),
        RecurrenceFrequency.Yearly => baseDate.AddYears(step),
        _ => baseDate.AddMonths(step)
    };

    private static FinancialTitleDto MapDto(FinancialTitle t, DateOnly today)
    {
        var effectiveStatus = t.Status;
        if (effectiveStatus is TitleStatus.Pending or TitleStatus.PartiallyPaid && t.DueDate < today && t.PaidAmount == 0)
        {
            effectiveStatus = TitleStatus.Overdue;
        }

        return new FinancialTitleDto(
            t.Id,
            t.TitleType,
            t.Description,
            t.ContactId,
            t.Contact?.Name,
            t.CategoryId,
            t.Category?.Name ?? string.Empty,
            t.DefaultAccountId,
            t.Amount,
            t.PaidAmount,
            t.RemainingAmount,
            t.IssueDate,
            t.DueDate,
            effectiveStatus,
            t.InstallmentGroupId,
            t.InstallmentNumber,
            t.InstallmentTotal,
            t.RecurrenceRuleId,
            t.Notes,
            t.Settlements
                .OrderByDescending(s => s.SettlementDate)
                .ThenByDescending(s => s.CreatedAt)
                .Select(s => new TitleSettlementDto(
                    s.Id,
                    s.FinancialAccountId,
                    s.FinancialAccount?.Name ?? string.Empty,
                    s.Amount,
                    s.SettlementDate,
                    s.PaymentMethod,
                    s.Notes,
                    s.IsReversed,
                    s.ReversedAt,
                    s.ReversalReason,
                    s.CreatedAt))
                .ToList());
    }
}
