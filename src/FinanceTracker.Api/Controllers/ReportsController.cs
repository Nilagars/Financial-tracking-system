using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Tags("Отчёты")]
public class ReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyReportDto>> Monthly(
        [FromQuery, BindRequired] int year,
        [FromQuery, BindRequired] int month,
        [FromQuery] int? userId,
        [FromQuery] int? accountId,
        CancellationToken ct) =>
        Ok(await reports.GetMonthlyAsync(year, month, userId, accountId, ct));
}
