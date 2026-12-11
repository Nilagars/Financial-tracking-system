using FinanceTracker.Api.Data;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Services;

public interface IAccountService
{
    Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken ct = default);
    Task<List<AccountDto>> GetAllAsync(int? userId, CancellationToken ct = default);
    Task<AccountDto> GetAsync(int id, CancellationToken ct = default);
    Task<List<UserBalancesDto>> GetBalancesByNameAsync(string firstName, string lastName, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public class AccountService(AppDbContext db) : IAccountService
{
    public async Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (name.Length == 0)
            throw new BusinessRuleException("Название счёта не может быть пустым.");
        Money.EnsureNonNegative(request.InitialBalance);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, ct)
                   ?? throw new NotFoundException($"Пользователь с id={request.UserId} не найден.");

        if (await db.Accounts.AnyAsync(a => a.UserId == user.Id && a.Name == name, ct))
            throw new ConflictException($"У пользователя уже есть счёт «{name}».");

        var account = new Account { Name = name, Balance = request.InitialBalance, UserId = user.Id };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);

        return new AccountDto(account.Id, account.Name, account.Balance, user.Id, FullName(user));
    }

    public Task<List<AccountDto>> GetAllAsync(int? userId, CancellationToken ct = default)
    {
        var query = db.Accounts.AsNoTracking();
        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId.Value);

        return query
            .OrderBy(a => a.UserId).ThenBy(a => a.Name)
            .Select(a => new AccountDto(a.Id, a.Name, a.Balance, a.UserId,
                a.User.FirstName + " " + a.User.LastName))
            .ToListAsync(ct);
    }

    public async Task<AccountDto> GetAsync(int id, CancellationToken ct = default) =>
        await db.Accounts.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AccountDto(a.Id, a.Name, a.Balance, a.UserId,
                a.User.FirstName + " " + a.User.LastName))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Счёт с id={id} не найден.");

    public async Task<List<UserBalancesDto>> GetBalancesByNameAsync(
        string firstName, string lastName, CancellationToken ct = default)
    {
        var first = firstName.Trim();
        var last = lastName.Trim();
        var users = await db.Users.AsNoTracking().Include(u => u.Accounts).ToListAsync(ct);
        var matches = users
            .Where(u => string.Equals(u.FirstName, first, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(u.LastName, last, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
            throw new NotFoundException($"Пользователь «{first} {last}» не найден.");

        return matches.Select(u =>
        {
            var accounts = u.Accounts
                .OrderBy(a => a.Name)
                .Select(a => new AccountDto(a.Id, a.Name, a.Balance, u.Id, FullName(u)))
                .ToList();
            return new UserBalancesDto(u.Id, FullName(u), accounts, accounts.Sum(a => a.Balance));
        }).ToList();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct)
                      ?? throw new NotFoundException($"Счёт с id={id} не найден.");

        if (await db.FinancialOperations.AnyAsync(o => o.AccountId == id, ct))
            throw new ConflictException($"Счёт «{account.Name}» нельзя удалить: по нему есть операции.");

        db.Accounts.Remove(account);
        await db.SaveChangesAsync(ct);
    }

    private static string FullName(User u) => $"{u.FirstName} {u.LastName}";
}
