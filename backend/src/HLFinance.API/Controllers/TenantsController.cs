using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HLFinance.API.Filters;
using HLFinance.Application.Auth;
using HLFinance.Application.Tenants;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/[controller]")]
public sealed class TenantsController : ControllerBase
{
    private readonly TenantService _tenantService;

    public TenantsController(TenantService tenantService)
    {
        _tenantService = tenantService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TenantSummaryDto>>> ListMine(CancellationToken ct)
    {
        var tenants = await _tenantService.ListUserTenantsAsync(GetCurrentUserId(), ct);
        return Ok(tenants);
    }

    [HttpPost]
    public async Task<ActionResult<TenantDetailDto>> Create([FromBody] CreateTenantRequest request, CancellationToken ct)
    {
        var created = await _tenantService.CreateTenantAsync(GetCurrentUserId(), request, ct);
        return Created($"/api/v1/tenants/current", created);
    }

    [HttpGet("current")]
    [RequireTenant]
    public async Task<ActionResult<TenantDetailDto>> GetCurrent(CancellationToken ct)
    {
        var tenant = await _tenantService.GetCurrentTenantAsync(ct);
        return Ok(tenant);
    }

    [HttpPut("current")]
    [RequireTenant]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin)]
    public async Task<ActionResult<TenantDetailDto>> UpdateCurrent([FromBody] UpdateTenantRequest request, CancellationToken ct)
    {
        var updated = await _tenantService.UpdateCurrentTenantAsync(request, ct);
        return Ok(updated);
    }

    [HttpGet("current/members")]
    [RequireTenant]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin)]
    public async Task<ActionResult<IReadOnlyList<TenantMemberDto>>> ListMembers(CancellationToken ct)
    {
        var members = await _tenantService.ListMembersAsync(ct);
        return Ok(members);
    }

    [HttpPost("current/members")]
    [RequireTenant]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin)]
    public async Task<ActionResult<TenantMemberDto>> AddMember([FromBody] AddTenantMemberRequest request, CancellationToken ct)
    {
        var member = await _tenantService.AddMemberAsync(request, ct);
        return Created($"/api/v1/tenants/current/members/{member.UserId}", member);
    }

    [HttpPatch("current/members/{userId:guid}")]
    [RequireTenant]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin)]
    public async Task<ActionResult<TenantMemberDto>> UpdateMember(
        Guid userId,
        [FromBody] UpdateTenantMemberRequest request,
        CancellationToken ct)
    {
        var member = await _tenantService.UpdateMemberAsync(userId, request, ct);
        return Ok(member);
    }

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(raw, out var userId))
            throw new TenantAccessDeniedException("Usuário não identificado no token.");

        return userId;
    }
}
