using FluentValidation;
using HLFinance.Application.Auth;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using HLFinance.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.Application.Tenants;

public sealed class TenantService
{
    private readonly IAppDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IValidator<CreateTenantRequest> _createValidator;
    private readonly IValidator<UpdateTenantRequest> _updateValidator;
    private readonly IValidator<AddTenantMemberRequest> _addMemberValidator;

    public TenantService(
        IAppDbContext db,
        ITenantContext tenantContext,
        IValidator<CreateTenantRequest> createValidator,
        IValidator<UpdateTenantRequest> updateValidator,
        IValidator<AddTenantMemberRequest> addMemberValidator)
    {
        _db = db;
        _tenantContext = tenantContext;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _addMemberValidator = addMemberValidator;
    }

    public async Task<IReadOnlyList<TenantSummaryDto>> ListUserTenantsAsync(Guid userId, CancellationToken ct)
    {
        return await _db.TenantUsers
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
    }

    public async Task<TenantDetailDto> CreateTenantAsync(Guid userId, CreateTenantRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var tenant = new Tenant
        {
            LegalName = request.LegalName.Trim(),
            TradeName = request.TradeName.Trim(),
            Document = NormalizeDocument(request.Document),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim().ToLowerInvariant(),
            Address = request.Address?.Trim(),
            City = request.City?.Trim(),
            State = request.State?.Trim().ToUpperInvariant(),
            ZipCode = request.ZipCode?.Trim(),
            IsActive = true
        };

        var link = new TenantUser
        {
            TenantId = tenant.Id,
            UserId = userId,
            Role = TenantRole.Owner,
            IsActive = true
        };

        _db.Tenants.Add(tenant);
        _db.TenantUsers.Add(link);
        await _db.SaveChangesAsync(ct);

        return MapDetail(tenant, TenantRole.Owner);
    }

    public async Task<TenantDetailDto> GetCurrentTenantAsync(CancellationToken ct)
    {
        var tenantId = EnsureTenantId();
        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && t.IsActive, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        return MapDetail(tenant, _tenantContext.Role ?? TenantRole.Viewer);
    }

    public async Task<TenantDetailDto> UpdateCurrentTenantAsync(UpdateTenantRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);
        var tenantId = EnsureTenantId();

        var tenant = await _db.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId && t.IsActive, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        tenant.LegalName = request.LegalName.Trim();
        tenant.TradeName = request.TradeName.Trim();
        tenant.Document = NormalizeDocument(request.Document);
        tenant.Phone = request.Phone?.Trim();
        tenant.Email = request.Email?.Trim().ToLowerInvariant();
        tenant.Address = request.Address?.Trim();
        tenant.City = request.City?.Trim();
        tenant.State = request.State?.Trim().ToUpperInvariant();
        tenant.ZipCode = request.ZipCode?.Trim();
        tenant.Currency = request.Currency.Trim().ToUpperInvariant();
        tenant.Timezone = request.Timezone.Trim();

        await _db.SaveChangesAsync(ct);

        return MapDetail(tenant, _tenantContext.Role ?? TenantRole.Admin);
    }

    public async Task<IReadOnlyList<TenantMemberDto>> ListMembersAsync(CancellationToken ct)
    {
        EnsureTenantId();

        return await _db.TenantUsers
            .AsNoTracking()
            .Include(tu => tu.User)
            .OrderBy(tu => tu.User.FullName)
            .Select(tu => new TenantMemberDto(
                tu.UserId,
                tu.User.FullName,
                tu.User.Email,
                tu.Role,
                tu.IsActive))
            .ToListAsync(ct);
    }

    public async Task<TenantMemberDto> AddMemberAsync(AddTenantMemberRequest request, CancellationToken ct)
    {
        await _addMemberValidator.ValidateAndThrowAsync(request, ct);
        var tenantId = EnsureTenantId();

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive, ct)
            ?? throw new NotFoundException("Usuário não encontrado com o e-mail informado.");

        var existing = await _db.TenantUsers
            .FirstOrDefaultAsync(tu => tu.UserId == user.Id, ct);

        if (existing is not null)
        {
            if (existing.IsActive)
                throw new DomainException("Usuário já está vinculado a esta empresa.", "member_already_exists");

            existing.IsActive = true;
            existing.Role = request.Role;
        }
        else
        {
            existing = new TenantUser
            {
                TenantId = tenantId,
                UserId = user.Id,
                Role = request.Role,
                IsActive = true
            };
            _db.TenantUsers.Add(existing);
        }

        await _db.SaveChangesAsync(ct);
        return new TenantMemberDto(user.Id, user.FullName, user.Email, existing.Role, existing.IsActive);
    }

    public async Task<TenantMemberDto> UpdateMemberAsync(Guid targetUserId, UpdateTenantMemberRequest request, CancellationToken ct)
    {
        EnsureTenantId();

        var link = await _db.TenantUsers
            .Include(tu => tu.User)
            .FirstOrDefaultAsync(tu => tu.UserId == targetUserId, ct)
            ?? throw new NotFoundException("Vínculo de usuário não encontrado nesta empresa.");

        if (_tenantContext.UserId == targetUserId && !request.IsActive)
            throw new DomainException("Você não pode desativar seu próprio acesso.", "cannot_disable_self");

        link.Role = request.Role;
        link.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);

        return new TenantMemberDto(link.UserId, link.User.FullName, link.User.Email, link.Role, link.IsActive);
    }

    private Guid EnsureTenantId()
    {
        if (!_tenantContext.HasTenant)
            throw new TenantAccessDeniedException("Cabeçalho X-Tenant-Id obrigatório.");

        return _tenantContext.TenantId!.Value;
    }

    private static TenantDetailDto MapDetail(Tenant tenant, TenantRole role) => new(
        tenant.Id,
        tenant.LegalName,
        tenant.TradeName,
        tenant.Document,
        tenant.Phone,
        tenant.Email,
        tenant.Address,
        tenant.City,
        tenant.State,
        tenant.ZipCode,
        tenant.Currency,
        tenant.Timezone,
        role);

    private static string NormalizeDocument(string document)
        => new(document.Where(char.IsDigit).ToArray());
}
