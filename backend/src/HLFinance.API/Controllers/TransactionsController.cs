using HLFinance.API.Filters;
using HLFinance.Application.FinancialAccounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/[controller]")]
public sealed class TransactionsController : ControllerBase
{
    private readonly FinancialAccountService _service;

    public TransactionsController(FinancialAccountService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> List(
        [FromQuery] Guid? accountId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct)
        => Ok(await _service.GetStatementAsync(accountId, startDate, endDate, ct));
}
