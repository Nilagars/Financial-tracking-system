using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/operations")]
[Tags("Операции")]
public class OperationsController(IOperationService operations) : ControllerBase
{
    [HttpPost("deposit")]
    [ProducesResponseType(typeof(OperationDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Deposit(MoneyOperationRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await operations.DepositAsync(request, ct));
    [HttpPost("withdraw")]
    [ProducesResponseType(typeof(OperationDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Withdraw(MoneyOperationRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await operations.WithdrawAsync(request, ct));
    [HttpPost("transfer")]
    [ProducesResponseType(typeof(TransferResultDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Transfer(TransferRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await operations.TransferAsync(request, ct));
    [HttpGet]
    public async Task<ActionResult<PagedResult<OperationDto>>> Search(
        [FromQuery] OperationQuery query, CancellationToken ct) =>
        Ok(await operations.SearchAsync(query, ct));
}
