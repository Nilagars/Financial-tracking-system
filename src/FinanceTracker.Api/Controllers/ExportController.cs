using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/export")]
[Tags("Экспорт")]
public class ExportController(IExportService export) : ControllerBase
{
    [HttpGet("operations")]
    [Produces("text/csv")]
    public async Task<IActionResult> ExportOperations(
        [FromQuery, BindRequired] DateTime from,
        [FromQuery, BindRequired] DateTime to,
        [FromQuery] int? accountId,
        [FromQuery] int? userId,
        CancellationToken ct)
    {
        var query = new OperationQuery { From = from, To = to, AccountId = accountId, UserId = userId };
        var bytes = await export.ExportCsvAsync(query, ct);
        var fileName = $"operations_{from:yyyyMMdd}_{to:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }
}
