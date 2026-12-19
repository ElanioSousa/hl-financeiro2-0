using HLFinance.API.Filters;
using HLFinance.Application.Titles;
using HLFinance.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/[controller]")]
public sealed class ReceivablesController : ControllerBase
{
    private readonly FinancialTitleService _service;

    public ReceivablesController(FinancialTitleService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<FinancialTitleDto>>> List([FromQuery] TitleFilterRequest filter, CancellationToken ct)
        => Ok(await _service.ListAsync(TitleType.Receivable, filter, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FinancialTitleDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(TitleType.Receivable, id, ct));

    [HttpPost]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<IReadOnlyList<FinancialTitleDto>>> Create([FromBody] CreateTitleRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(TitleType.Receivable, request, ct);
        return Created($"/api/v1/receivables/{created[0].Id}", created);
    }

    [HttpPut("{id:guid}")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<FinancialTitleDto>> Update(Guid id, [FromBody] UpdateTitleRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(TitleType.Receivable, id, request, ct));

    [HttpPost("{id:guid}/settlements")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<FinancialTitleDto>> Settle(
        Guid id,
        [FromBody] SettleTitleRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
        => Ok(await _service.SettleAsync(TitleType.Receivable, id, request, idempotencyKey, ct));

    [HttpPost("{id:guid}/settlements/{settlementId:guid}/reverse")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin)]
    public async Task<ActionResult<FinancialTitleDto>> ReverseSettlement(
        Guid id,
        Guid settlementId,
        [FromBody] ReverseSettlementRequest request,
        CancellationToken ct)
        => Ok(await _service.ReverseSettlementAsync(TitleType.Receivable, id, settlementId, request, ct));

    [HttpPost("{id:guid}/cancel")]
    [RequireTenantRole(TenantRole.Owner, TenantRole.Admin, TenantRole.Operator)]
    public async Task<ActionResult<FinancialTitleDto>> Cancel(Guid id, CancellationToken ct)
        => Ok(await _service.CancelAsync(TitleType.Receivable, id, ct));
}
