using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using FinanceTracker.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Tests;

public class ServiceTests : IDisposable
{
    private const int Salary = 1;
    private const int Groceries = 4;
    private const int Transport = 5;

    private readonly TestDb _t = new();
    private readonly UserService _users;
    private readonly AccountService _accounts;
    private readonly CategoryService _categories;
    private readonly OperationService _ops;
    private readonly ReportService _reports;
    private readonly ExportService _export;

    public ServiceTests()
    {
        _users = new UserService(_t.Db);
        _accounts = new AccountService(_t.Db);
        _categories = new CategoryService(_t.Db);
        _ops = new OperationService(_t.Db);
        _reports = new ReportService(_t.Db);
        _export = new ExportService(_t.Db);
    }

    public void Dispose() => _t.Dispose();

    private async Task<int> NewUser(string first = "Иван", string last = "Петров") =>
        (await _users.CreateAsync(new CreateUserRequest { FirstName = first, LastName = last })).Id;

    private async Task<int> NewAccount(int userId, decimal balance, string name = "Карта") =>
        (await _accounts.CreateAsync(new CreateAccountRequest { UserId = userId, Name = name, InitialBalance = balance })).Id;

    private async Task<decimal> BalanceOf(int accountId) =>
        (await _t.Db.Accounts.AsNoTracking().SingleAsync(a => a.Id == accountId)).Balance;

    private static MoneyOperationRequest Op(int account, int category, decimal amount, DateTime? date = null) =>
        new() { AccountId = account, CategoryId = category, Amount = amount, Date = date };

    [Fact]
    public async Task Migration_seeds_base_categories()
    {
        var all = await _categories.GetAllAsync(null);
        Assert.True(all.Count >= 9);
        Assert.Contains(all, c => c.Name == "Зарплата" && c.Type == CategoryType.Income);
        Assert.Contains(all, c => c.Name == "Продукты" && c.Type == CategoryType.Expense);
    }

    [Fact]
    public async Task Deposit_increases_balance_and_records_operation()
    {
        var acc = await NewAccount(await NewUser(), 100m);
        var op = await _ops.DepositAsync(Op(acc, Salary, 50.50m));

        Assert.Equal(150.50m, await BalanceOf(acc));
        Assert.Equal(OperationKind.Income, op.Kind);
    }

    [Fact]
    public async Task Decimal_arithmetic_is_exact()
    {
        var acc = await NewAccount(await NewUser(), 0m);
        await _ops.DepositAsync(Op(acc, Salary, 0.10m));
        await _ops.DepositAsync(Op(acc, Salary, 0.20m));

        Assert.Equal(0.30m, await BalanceOf(acc));
    }

    [Fact]
    public async Task Withdraw_decreases_balance()
    {
        var acc = await NewAccount(await NewUser(), 100m);
        await _ops.WithdrawAsync(Op(acc, Groceries, 30m));

        Assert.Equal(70m, await BalanceOf(acc));
    }

    [Fact]
    public async Task Withdraw_below_zero_is_rejected_and_balance_unchanged()
    {
        var acc = await NewAccount(await NewUser(), 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.WithdrawAsync(Op(acc, Groceries, 100.01m)));

        Assert.Equal(100m, await BalanceOf(acc));
        Assert.Equal(0, await _t.Db.FinancialOperations.CountAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Non_positive_amount_is_rejected(decimal amount)
    {
        var acc = await NewAccount(await NewUser(), 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.DepositAsync(Op(acc, Salary, amount)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.WithdrawAsync(Op(acc, Groceries, amount)));
    }

    [Fact]
    public async Task Amount_with_more_than_two_decimals_is_rejected()
    {
        var acc = await NewAccount(await NewUser(), 100m);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.DepositAsync(Op(acc, Salary, 1.234m)));
    }

    [Fact]
    public async Task Category_type_must_match_operation()
    {
        var acc = await NewAccount(await NewUser(), 100m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.DepositAsync(Op(acc, Groceries, 10m)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.WithdrawAsync(Op(acc, Salary, 10m)));
    }

    [Fact]
    public async Task Transfer_moves_money_and_creates_two_linked_operations()
    {
        var user = await NewUser();
        var a = await NewAccount(user, 200m, "Карта");
        var b = await NewAccount(user, 0m, "Наличные");

        var result = await _ops.TransferAsync(new TransferRequest { FromAccountId = a, ToAccountId = b, Amount = 75m });

        Assert.Equal(125m, await BalanceOf(a));
        Assert.Equal(75m, await BalanceOf(b));
        Assert.Equal(result.TransferId, result.Outgoing.TransferId);
        Assert.Equal(result.TransferId, result.Incoming.TransferId);
        Assert.Equal(2, await _t.Db.FinancialOperations.CountAsync(o => o.TransferId == result.TransferId));
    }

    [Fact]
    public async Task Transfer_with_insufficient_funds_changes_nothing()
    {
        var user = await NewUser();
        var a = await NewAccount(user, 10m, "Карта");
        var b = await NewAccount(user, 5m, "Наличные");

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _ops.TransferAsync(new TransferRequest { FromAccountId = a, ToAccountId = b, Amount = 50m }));

        Assert.Equal(10m, await BalanceOf(a));
        Assert.Equal(5m, await BalanceOf(b));
        Assert.Equal(0, await _t.Db.FinancialOperations.CountAsync());
    }

    [Fact]
    public async Task Transfer_to_same_or_foreign_account_is_rejected()
    {
        var u1 = await NewUser("Иван", "Петров");
        var u2 = await NewUser("Мария", "Сидорова");
        var a = await NewAccount(u1, 100m);
        var foreign = await NewAccount(u2, 0m);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _ops.TransferAsync(new TransferRequest { FromAccountId = a, ToAccountId = a, Amount = 10m }));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _ops.TransferAsync(new TransferRequest { FromAccountId = a, ToAccountId = foreign, Amount = 10m }));
    }

    [Fact]
    public async Task Category_with_operations_cannot_be_deleted()
    {
        var acc = await NewAccount(await NewUser(), 100m);
        await _ops.WithdrawAsync(Op(acc, Groceries, 10m));

        await Assert.ThrowsAsync<ConflictException>(() => _categories.DeleteAsync(Groceries));
        Assert.True(await _t.Db.Categories.AnyAsync(c => c.Id == Groceries));
    }

    [Fact]
    public async Task Unused_category_can_be_created_and_deleted()
    {
        var created = await _categories.CreateAsync(new CategoryRequest { Name = "Хобби", Type = CategoryType.Expense });
        await _categories.DeleteAsync(created.Id);

        Assert.False(await _t.Db.Categories.AnyAsync(c => c.Id == created.Id));
    }

    [Fact]
    public async Task Account_with_operations_cannot_be_deleted()
    {
        var acc = await NewAccount(await NewUser(), 100m);
        await _ops.DepositAsync(Op(acc, Salary, 10m));

        await Assert.ThrowsAsync<ConflictException>(() => _accounts.DeleteAsync(acc));
    }

    [Fact]
    public async Task Balances_can_be_found_by_first_and_last_name_ignoring_case()
    {
        var user = await NewUser("Иван", "Петров");
        await NewAccount(user, 100m, "Карта");
        await NewAccount(user, 50m, "Наличные");

        var result = await _accounts.GetBalancesByNameAsync("иван", "ПЕТРОВ");

        var single = Assert.Single(result);
        Assert.Equal(150m, single.Total);
        Assert.Equal(2, single.Accounts.Count);
        await Assert.ThrowsAsync<NotFoundException>(() => _accounts.GetBalancesByNameAsync("Нет", "Такого"));
    }

    [Fact]
    public async Task Search_filters_by_date_range_and_category()
    {
        var acc = await NewAccount(await NewUser(), 1000m);
        await _ops.DepositAsync(Op(acc, Salary, 100m, new DateTime(2025, 1, 10)));
        await _ops.WithdrawAsync(Op(acc, Groceries, 10m, new DateTime(2025, 2, 10)));
        await _ops.WithdrawAsync(Op(acc, Transport, 5m, new DateTime(2025, 2, 28, 23, 30, 0)));

        var feb = await _ops.SearchAsync(new OperationQuery
        {
            From = new DateTime(2025, 2, 1), To = new DateTime(2025, 2, 28)
        });
        Assert.Equal(2, feb.Total);

        var food = await _ops.SearchAsync(new OperationQuery { CategoryId = Groceries });
        Assert.Single(food.Items);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _ops.SearchAsync(new OperationQuery
        {
            From = new DateTime(2025, 3, 1), To = new DateTime(2025, 2, 1)
        }));
    }

    [Fact]
    public async Task Monthly_report_sums_and_percentages()
    {
        var acc = await NewAccount(await NewUser(), 0m);
        var d = new DateTime(2025, 1, 15);
        await _ops.DepositAsync(Op(acc, Salary, 1000m, d));
        await _ops.WithdrawAsync(Op(acc, Groceries, 300m, d));
        await _ops.WithdrawAsync(Op(acc, Transport, 100m, d));
        await _ops.DepositAsync(Op(acc, Salary, 999m, new DateTime(2025, 2, 1))); // другой месяц

        var report = await _reports.GetMonthlyAsync(2025, 1, null, null);

        Assert.Equal(1000m, report.TotalIncome);
        Assert.Equal(400m, report.TotalExpense);
        Assert.Equal(600m, report.Net);
        Assert.Equal(75m, report.ExpensesByCategory.Single(x => x.Category == "Продукты").Percent);
        Assert.Equal(25m, report.ExpensesByCategory.Single(x => x.Category == "Транспорт").Percent);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _reports.GetMonthlyAsync(2025, 13, null, null));
    }

    [Fact]
    public async Task Transfers_are_not_counted_in_report()
    {
        var user = await NewUser();
        var a = await NewAccount(user, 500m, "Карта");
        var b = await NewAccount(user, 0m, "Наличные");
        await _ops.TransferAsync(new TransferRequest
        {
            FromAccountId = a, ToAccountId = b, Amount = 100m, Date = new DateTime(2025, 1, 5)
        });

        var report = await _reports.GetMonthlyAsync(2025, 1, null, null);

        Assert.Equal(0m, report.TotalIncome);
        Assert.Equal(0m, report.TotalExpense);
    }

    [Fact]
    public async Task Csv_export_contains_header_and_rows_for_period()
    {
        var acc = await NewAccount(await NewUser(), 0m);
        await _ops.DepositAsync(new MoneyOperationRequest
        {
            AccountId = acc, CategoryId = Salary, Amount = 123.45m,
            Date = new DateTime(2025, 1, 10, 9, 0, 0), Comment = "аванс; \"часть\""
        });
        await _ops.DepositAsync(Op(acc, Salary, 1m, new DateTime(2025, 3, 1)));

        var bytes = await _export.ExportCsvAsync(new OperationQuery
        {
            From = new DateTime(2025, 1, 1), To = new DateTime(2025, 1, 31)
        });
        var text = System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
        var lines = text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Id;Дата;Счёт;Тип;Категория;Сумма;Комментарий", lines[0]);
        Assert.Contains("123.45", lines[1]);
        Assert.Contains("\"аванс; \"\"часть\"\"\"", lines[1]);
    }

    [Fact]
    public async Task Csv_export_requires_period()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _export.ExportCsvAsync(new OperationQuery()));
    }
}
