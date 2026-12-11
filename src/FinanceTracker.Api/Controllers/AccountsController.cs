using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/accounts")]
[Tags("Счета")]
public class AccountsController(IAccountService accounts) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateAccountRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await accounts.CreateAsync(request, ct));
    [HttpGet]
    public async Task<ActionResult<List<AccountDto>>> GetAll([FromQuery] int? userId, CancellationToken ct) =>
        Ok(await accounts.GetAllAsync(userId, ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AccountDto>> Get(int id, CancellationToken ct) =>
        Ok(await accounts.GetAsync(id, ct));
    [HttpGet("balances")]
    public async Task<ActionResult<List<UserBalancesDto>>> GetBalancesByName(
        [FromQuery] string firstName, [FromQuery] string lastName, CancellationToken ct) =>
        Ok(await accounts.GetBalancesByNameAsync(firstName, lastName, ct));
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await accounts.DeleteAsync(id, ct);
        return NoContent();
    }
}
