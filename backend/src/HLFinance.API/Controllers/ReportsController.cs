using HLFinance.API.Filters;
using HLFinance.Application.Reports;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HLFinance.API.Controllers;

[ApiController]
[Authorize]
[RequireTenant]
[Route("api/v1/[controller]")]
public sealed class ReportsController : ControllerBase
{
    private readonly DashboardAndReportsService _service;
    private readonly IDateTimeProvider _dateTime;

    public ReportsController(DashboardAndReportsService service, IDateTimeProvider dateTime)
    {
        _service = service;
        _dateTime = dateTime;
    }

    [HttpGet("cash-flow")]
    public async Task<ActionResult<IReadOnlyList<CashFlowPointDto>>> CashFlow(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string mode = "realized",
        CancellationToken ct = default)
    {
        var (start, end) = ResolvePeriod(startDate, endDate);
        return Ok(await _service.GetCashFlowAsync(start, end, mode, ct));
    }

    [HttpGet("by-category")]
    public async Task<ActionResult<IReadOnlyList<CategoryReportItemDto>>> ByCategory(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] CategoryType? type,
        CancellationToken ct = default)
    {
        var (start, end) = ResolvePeriod(startDate, endDate);
        return Ok(await _service.GetByCategoryAsync(start, end, type, ct));
    }

    [HttpGet("pending-titles")]
    public async Task<ActionResult<IReadOnlyList<PendingTitleReportItemDto>>> PendingTitles(
        [FromQuery] bool onlyOverdue = false,
        CancellationToken ct = default)
        => Ok(await _service.GetPendingTitlesAsync(onlyOverdue, ct));

    [HttpGet("income-statement")]
    public async Task<ActionResult<IncomeStatementDto>> IncomeStatement(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken ct = default)
    {
        var (start, end) = ResolvePeriod(startDate, endDate);
        return Ok(await _service.GetIncomeStatementAsync(start, end, ct));
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string mode = "realized",
        CancellationToken ct = default)
    {
        var (start, end) = ResolvePeriod(startDate, endDate);
        var bytes = await _service.ExportCashFlowCsvAsync(start, end, mode, ct);
        return File(bytes, "text/csv; charset=utf-8", $"fluxo-caixa-{mode}-{start:yyyyMMdd}-{end:yyyyMMdd}.csv");
    }

    private (DateOnly Start, DateOnly End) ResolvePeriod(DateOnly? startDate, DateOnly? endDate)
    {
        var today = _dateTime.TodayBrazil;
        var start = startDate ?? new DateOnly(today.Year, today.Month, 1);
        var end = endDate ?? start.AddMonths(1).AddDays(-1);
        return (start, end);
    }
}
