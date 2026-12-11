using FinanceTracker.Api.Data;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Services;

public interface IReportService
{
    Task<MonthlyReportDto> GetMonthlyAsync(int year, int month, int? userId, int? accountId, CancellationToken ct = default);
}

public class ReportService(AppDbContext db) : IReportService
{
    public async Task<MonthlyReportDto> GetMonthlyAsync(
        int year, int month, int? userId, int? accountId, CancellationToken ct = default)
    {
        if (month is < 1 or > 12)
            throw new BusinessRuleException("Месяц должен быть числом от 1 до 12.");
        if (year is < 2000 or > 2100)
            throw new BusinessRuleException("Год должен быть в диапазоне 2000–2100.");

        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);

        var query = db.FinancialOperations.AsNoTracking()
            .Where(o => o.Date >= start && o.Date < end
                        && (o.Kind == OperationKind.Income || o.Kind == OperationKind.Expense));

        if (userId.HasValue)
            query = query.Where(o => o.Account.UserId == userId.Value);
        if (accountId.HasValue)
            query = query.Where(o => o.AccountId == accountId.Value);
        var rows = await query
            .Select(o => new { o.Kind, o.Amount, CategoryName = o.Category!.Name })
            .ToListAsync(ct);

        var income = rows.Where(r => r.Kind == OperationKind.Income).ToList();
        var expense = rows.Where(r => r.Kind == OperationKind.Expense).ToList();

        var totalIncome = income.Sum(r => r.Amount);
        var totalExpense = expense.Sum(r => r.Amount);

        return new MonthlyReportDto(
            year, month, totalIncome, totalExpense, totalIncome - totalExpense,
            Group(expense.Select(r => (r.CategoryName, r.Amount)), totalExpense),
            Group(income.Select(r => (r.CategoryName, r.Amount)), totalIncome));
    }

    private static List<CategoryShareDto> Group(IEnumerable<(string Category, decimal Amount)> rows, decimal total) =>
        rows.GroupBy(r => r.Category)
            .Select(g =>
            {
                var sum = g.Sum(x => x.Amount);
                var percent = total == 0 ? 0m : Math.Round(sum / total * 100m, 2);
                return new CategoryShareDto(g.Key, sum, percent);
            })
            .OrderByDescending(x => x.Amount)
            .ToList();
}
