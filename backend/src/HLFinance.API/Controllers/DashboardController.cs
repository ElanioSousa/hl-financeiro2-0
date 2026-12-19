using HLFinance.API.Filters;
using HLFinance.Application.Reports;
using HLFinance.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/[controller]")]
public sealed class DashboardController : ControllerBase
{
    private readonly DashboardAndReportsService _service;
    private readonly IDateTimeProvider _dateTime;

    public DashboardController(DashboardAndReportsService service, IDateTimeProvider dateTime)
    {
        _service = service;
        _dateTime = dateTime;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct)
    {
        var today = _dateTime.TodayBrazil;
        var start = startDate ?? new DateOnly(today.Year, today.Month, 1);
        var end = endDate ?? start.AddMonths(1).AddDays(-1);
        return Ok(await _service.GetDashboardSummaryAsync(start, end, ct));
    }
}
