using FinanceTracker.Api.Data;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Services;

public interface IOperationService
{
    Task<OperationDto> DepositAsync(MoneyOperationRequest request, CancellationToken ct = default);
    Task<OperationDto> WithdrawAsync(MoneyOperationRequest request, CancellationToken ct = default);
    Task<TransferResultDto> TransferAsync(TransferRequest request, CancellationToken ct = default);
    Task<PagedResult<OperationDto>> SearchAsync(OperationQuery query, CancellationToken ct = default);
}

public class OperationService(AppDbContext db) : IOperationService
{
    public Task<OperationDto> DepositAsync(MoneyOperationRequest request, CancellationToken ct = default) =>
        ApplyAsync(request, OperationKind.Income, ct);

    public Task<OperationDto> WithdrawAsync(MoneyOperationRequest request, CancellationToken ct = default) =>
        ApplyAsync(request, OperationKind.Expense, ct);
    private async Task<OperationDto> ApplyAsync(MoneyOperationRequest request, OperationKind kind, CancellationToken ct)
    {
        Money.EnsurePositive(request.Amount);

        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId, ct)
                      ?? throw new NotFoundException($"Счёт с id={request.AccountId} не найден.");
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct)
                       ?? throw new NotFoundException($"Категория с id={request.CategoryId} не найдена.");

        var expectedType = kind == OperationKind.Income ? CategoryType.Income : CategoryType.Expense;
        if (category.Type != expectedType)
            throw new BusinessRuleException(kind == OperationKind.Income
                ? $"Для пополнения нужна категория дохода, а «{category.Name}» — категория расходов."
                : $"Для списания нужна категория расхода, а «{category.Name}» — категория доходов.");

        if (kind == OperationKind.Expense)
            EnsureSufficientFunds(account, request.Amount);

        account.Balance += kind == OperationKind.Income ? request.Amount : -request.Amount;

        var operation = new FinancialOperation
        {
            AccountId = account.Id,
            CategoryId = category.Id,
            Kind = kind,
            Amount = request.Amount,
            Date = request.Date ?? DateTime.Now,
            Comment = NormalizeComment(request.Comment)
        };
        db.FinancialOperations.Add(operation);
        await db.SaveChangesAsync(ct);

        return ToDto(operation, account.Name, category.Name);
    }
    public async Task<TransferResultDto> TransferAsync(TransferRequest request, CancellationToken ct = default)
    {
        Money.EnsurePositive(request.Amount);

        if (request.FromAccountId == request.ToAccountId)
            throw new BusinessRuleException("Счета списания и зачисления должны отличаться.");

        var from = await db.Accounts.FirstOrDefaultAsync(a => a.Id == request.FromAccountId, ct)
                   ?? throw new NotFoundException($"Счёт с id={request.FromAccountId} не найден.");
        var to = await db.Accounts.FirstOrDefaultAsync(a => a.Id == request.ToAccountId, ct)
                 ?? throw new NotFoundException($"Счёт с id={request.ToAccountId} не найден.");

        if (from.UserId != to.UserId)
            throw new BusinessRuleException("Переводы разрешены только между своими счетами.");

        EnsureSufficientFunds(from, request.Amount);

        var transferId = Guid.NewGuid();
        var date = request.Date ?? DateTime.Now;
        var comment = NormalizeComment(request.Comment);

        var outgoing = new FinancialOperation
        {
            AccountId = from.Id, Kind = OperationKind.TransferOut, Amount = request.Amount,
            Date = date, Comment = comment, TransferId = transferId
        };
        var incoming = new FinancialOperation
        {
            AccountId = to.Id, Kind = OperationKind.TransferIn, Amount = request.Amount,
            Date = date, Comment = comment, TransferId = transferId
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        from.Balance -= request.Amount;
        to.Balance += request.Amount;
        db.FinancialOperations.AddRange(outgoing, incoming);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new TransferResultDto(transferId,
            ToDto(outgoing, from.Name, null),
            ToDto(incoming, to.Name, null));
    }

    public async Task<PagedResult<OperationDto>> SearchAsync(OperationQuery query, CancellationToken ct = default)
    {
        ValidateQuery(query);

        var filtered = db.FinancialOperations.AsNoTracking().ApplyFilter(query);
        var total = await filtered.CountAsync(ct);

        var items = await filtered
            .OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OperationDto(
                o.Id, o.AccountId, o.Account.Name,
                o.CategoryId, o.Category != null ? o.Category.Name : null,
                o.Kind, o.Amount, o.Date, o.Comment, o.TransferId))
            .ToListAsync(ct);

        return new PagedResult<OperationDto>(items, total, query.Page, query.PageSize);
    }

    public static void ValidateQuery(OperationQuery query)
    {
        if (query.From.HasValue && query.To.HasValue && query.From.Value.Date > query.To.Value.Date)
            throw new BusinessRuleException("Начало периода не может быть позже его конца.");
        if (query.Page < 1)
            throw new BusinessRuleException("Номер страницы должен быть не меньше 1.");
        if (query.PageSize is < 1 or > 200)
            throw new BusinessRuleException("Размер страницы должен быть от 1 до 200.");
    }

    private static void EnsureSufficientFunds(Account account, decimal amount)
    {
        if (account.Balance < amount)
            throw new BusinessRuleException(
                $"Недостаточно средств на счёте «{account.Name}»: доступно {account.Balance:0.00}, требуется {amount:0.00}. " +
                "Баланс не может уходить в минус.");
    }

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    private static OperationDto ToDto(FinancialOperation o, string accountName, string? categoryName) =>
        new(o.Id, o.AccountId, accountName, o.CategoryId, categoryName,
            o.Kind, o.Amount, o.Date, o.Comment, o.TransferId);
}

public static class OperationQueryExtensions
{
    public static IQueryable<FinancialOperation> ApplyFilter(
        this IQueryable<FinancialOperation> source, OperationQuery q)
    {
        if (q.From.HasValue)
        {
            var from = q.From.Value.Date;
            source = source.Where(o => o.Date >= from);
        }
        if (q.To.HasValue)
        {
            var toExclusive = q.To.Value.Date.AddDays(1);
            source = source.Where(o => o.Date < toExclusive);
        }
        if (q.AccountId.HasValue)
        {
            var accountId = q.AccountId.Value;
            source = source.Where(o => o.AccountId == accountId);
        }
        if (q.CategoryId.HasValue)
        {
            var categoryId = q.CategoryId.Value;
            source = source.Where(o => o.CategoryId == categoryId);
        }
        if (q.UserId.HasValue)
        {
            var userId = q.UserId.Value;
            source = source.Where(o => o.Account.UserId == userId);
        }
        if (q.Kind.HasValue)
        {
            var kind = q.Kind.Value;
            source = source.Where(o => o.Kind == kind);
        }
        return source;
    }
}
