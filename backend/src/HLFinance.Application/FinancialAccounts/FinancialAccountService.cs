using System.Text.Json;
using FluentValidation;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using HLFinance.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.FinancialAccounts;

public sealed class FinancialAccountService
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IValidator<CreateFinancialAccountRequest> _createValidator;
    private readonly IValidator<UpdateFinancialAccountRequest> _updateValidator;
    private readonly IValidator<BalanceAdjustmentRequest> _adjustmentValidator;
    private readonly IValidator<TransferRequest> _transferValidator;

    public FinancialAccountService(
        IAppDbContext db,
        ITenantContext tenantContext,
        IValidator<CreateFinancialAccountRequest> createValidator,
        IValidator<UpdateFinancialAccountRequest> updateValidator,
        IValidator<BalanceAdjustmentRequest> adjustmentValidator,
        IValidator<TransferRequest> transferValidator)
    {
        _db = db;
        _tenantContext = tenantContext;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _adjustmentValidator = adjustmentValidator;
        _transferValidator = transferValidator;
    }

    public async Task<IReadOnlyList<FinancialAccountDto>> ListAsync(bool? isActive, CancellationToken ct)
    {
        var query = _db.FinancialAccounts.AsNoTracking();
        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        return await query
            .OrderBy(x => x.Name)
            .Select(x => MapDto(x))
            .ToListAsync(ct);
    }

    public async Task<FinancialAccountDto> CreateAsync(CreateFinancialAccountRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        return await _db.ExecuteInTransactionAsync(async token =>
        {
            var account = new FinancialAccount
            {
                Name = request.Name.Trim(),
                AccountType = request.AccountType,
                BankName = request.BankName?.Trim(),
                Agency = request.Agency?.Trim(),
                AccountIdentifier = request.AccountIdentifier?.Trim(),
                InitialBalance = request.InitialBalance,
                InitialBalanceDate = request.InitialBalanceDate,
                CurrentBalance = request.InitialBalance,
                IsActive = true
            };

            _db.FinancialAccounts.Add(account);

            if (request.InitialBalance > 0)
            {
                _db.FinancialTransactions.Add(new FinancialTransaction
                {
                    FinancialAccountId = account.Id,
                    TransactionType = TransactionType.Inflow,
                    OriginType = TransactionOrigin.InitialBalance,
                    OriginId = account.Id,
                    Amount = request.InitialBalance,
                    TransactionDate = request.InitialBalanceDate,
                    Description = $"Saldo inicial — {account.Name}",
                    CreatedBy = _tenantContext.UserId
                });
            }

            await _db.SaveChangesAsync(token);
            return MapDto(account);
        }, ct);
    }

    public async Task<FinancialAccountDto> UpdateAsync(Guid id, UpdateFinancialAccountRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var account = await _db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Conta financeira não encontrada.");

        account.Name = request.Name.Trim();
        account.AccountType = request.AccountType;
        account.BankName = request.BankName?.Trim();
        account.Agency = request.Agency?.Trim();
        account.AccountIdentifier = request.AccountIdentifier?.Trim();
        account.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return MapDto(account);
    }

    public async Task<FinancialAccountDto> AdjustBalanceAsync(
        Guid id,
        BalanceAdjustmentRequest request,
        string? idempotencyKey,
        CancellationToken ct)
    {
        await _adjustmentValidator.ValidateAndThrowAsync(request, ct);

        const string endpoint = "POST /financial-accounts/adjustments";
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey && r.Endpoint == endpoint, ct);
            if (existing is not null)
                return JsonSerializer.Deserialize<FinancialAccountDto>(existing.ResponseBody)!;
        }

        return await _db.ExecuteInTransactionAsync(async token =>
        {
            var account = await _db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == id, token)
                ?? throw new NotFoundException("Conta financeira não encontrada.");

            var diff = request.NewBalance - account.CurrentBalance;
            if (diff == 0)
                return MapDto(account);

            account.CurrentBalance = request.NewBalance;

            _db.FinancialTransactions.Add(new FinancialTransaction
            {
                FinancialAccountId = account.Id,
                TransactionType = diff > 0 ? TransactionType.Inflow : TransactionType.Outflow,
                OriginType = TransactionOrigin.BalanceAdjustment,
                OriginId = account.Id,
                Amount = Math.Abs(diff),
                TransactionDate = request.AdjustmentDate,
                Description = $"Ajuste de saldo: {request.Reason.Trim()}",
                CreatedBy = _tenantContext.UserId
            });

            var dto = MapDto(account);

            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                _db.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    Endpoint = endpoint,
                    ResponseStatus = 200,
                    ResponseBody = JsonSerializer.Serialize(dto)
                });
            }

            await _db.SaveChangesAsync(token);
            return dto;
        }, ct);
    }

    public async Task<TransferResponse> TransferAsync(
        TransferRequest request,
        string? idempotencyKey,
        CancellationToken ct)
    {
        await _transferValidator.ValidateAndThrowAsync(request, ct);

        const string endpoint = "POST /financial-accounts/transfers";
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await _db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey && r.Endpoint == endpoint, ct);
            if (existing is not null)
                return JsonSerializer.Deserialize<TransferResponse>(existing.ResponseBody)!;
        }

        return await _db.ExecuteInTransactionAsync(async token =>
        {
            var source = await _db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == request.SourceAccountId && x.IsActive, token)
                ?? throw new NotFoundException("Conta de origem não encontrada ou inativa.");

            var dest = await _db.FinancialAccounts.FirstOrDefaultAsync(x => x.Id == request.DestinationAccountId && x.IsActive, token)
                ?? throw new NotFoundException("Conta de destino não encontrada ou inativa.");

            source.CurrentBalance -= request.Amount;
            dest.CurrentBalance += request.Amount;

            var transferGroupId = Guid.CreateVersion7();

            _db.FinancialTransactions.Add(new FinancialTransaction
            {
                FinancialAccountId = source.Id,
                TransactionType = TransactionType.Outflow,
                OriginType = TransactionOrigin.TransferOut,
                OriginId = transferGroupId,
                Amount = request.Amount,
                TransactionDate = request.TransferDate,
                Description = $"Transferência para {dest.Name}: {request.Description.Trim()}",
                TransferGroupId = transferGroupId,
                CreatedBy = _tenantContext.UserId
            });

            _db.FinancialTransactions.Add(new FinancialTransaction
            {
                FinancialAccountId = dest.Id,
                TransactionType = TransactionType.Inflow,
                OriginType = TransactionOrigin.TransferIn,
                OriginId = transferGroupId,
                Amount = request.Amount,
                TransactionDate = request.TransferDate,
                Description = $"Transferência de {source.Name}: {request.Description.Trim()}",
                TransferGroupId = transferGroupId,
                CreatedBy = _tenantContext.UserId
            });

            var response = new TransferResponse(
                transferGroupId,
                source.Id,
                source.CurrentBalance,
                dest.Id,
                dest.CurrentBalance,
                request.Amount,
                request.TransferDate);

            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                _db.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    IdempotencyKey = idempotencyKey,
                    Endpoint = endpoint,
                    ResponseStatus = 200,
                    ResponseBody = JsonSerializer.Serialize(response)
                });
            }

            await _db.SaveChangesAsync(token);
            return response;
        }, ct);
    }

    public async Task<IReadOnlyList<TransactionDto>> GetStatementAsync(
        Guid? accountId,
        DateOnly? startDate,
        DateOnly? endDate,
        CancellationToken ct)
    {
        var query = _db.FinancialTransactions
            .AsNoTracking()
            .Include(t => t.FinancialAccount)
            .AsQueryable();

        if (accountId.HasValue)
            query = query.Where(t => t.FinancialAccountId == accountId.Value);
        if (startDate.HasValue)
            query = query.Where(t => t.TransactionDate >= startDate.Value);
        if (endDate.HasValue)
            query = query.Where(t => t.TransactionDate <= endDate.Value);

        return await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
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
    }

    private static FinancialAccountDto MapDto(FinancialAccount x) => new(
        x.Id,
        x.Name,
        x.AccountType,
        x.BankName,
        x.Agency,
        x.AccountIdentifier,
        x.InitialBalance,
        x.InitialBalanceDate,
        x.CurrentBalance,
        x.IsActive);
}
