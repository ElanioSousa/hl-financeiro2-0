using HLFinance.API.Filters;
using HLFinance.Application.FinancialAccounts;
using HLFinance.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/financial-accounts")]
public sealed class FinancialAccountsController : ControllerBase
{
    private readonly FinancialAccountService _service;

    public FinancialAccountsController(FinancialAccountService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FinancialAccountDto>>> List([FromQuery] bool? isActive, CancellationToken ct)
        => Ok(await _service.ListAsync(isActive, ct));

    [HttpPost]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<FinancialAccountDto>> Create([FromBody] CreateFinancialAccountRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return Created($"/api/v1/financial-accounts/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<FinancialAccountDto>> Update(Guid id, [FromBody] UpdateFinancialAccountRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/adjustments")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin)]
    public async Task<ActionResult<FinancialAccountDto>> AdjustBalance(
        Guid id,
        [FromBody] BalanceAdjustmentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
        => Ok(await _service.AdjustBalanceAsync(id, request, idempotencyKey, ct));

    [HttpPost("transfers")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<TransferResponse>> Transfer(
        [FromBody] TransferRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
        => Ok(await _service.TransferAsync(request, idempotencyKey, ct));

    [HttpGet("{id:guid}/statement")]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> Statement(
        Guid id,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct)
        => Ok(await _service.GetStatementAsync(id, startDate, endDate, ct));
}
