using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Dtos;

public record UserDto(int Id, string FirstName, string LastName);

public record AccountDto(int Id, string Name, decimal Balance, int UserId, string OwnerName);

public record UserBalancesDto(int UserId, string FullName, IReadOnlyList<AccountDto> Accounts, decimal Total);

public record CategoryDto(int Id, string Name, CategoryType Type);

public record OperationDto(
    int Id,
    int AccountId,
    string AccountName,
    int? CategoryId,
    string? CategoryName,
    OperationKind Kind,
    decimal Amount,
    DateTime Date,
    string? Comment,
    Guid? TransferId);

public record TransferResultDto(Guid TransferId, OperationDto Outgoing, OperationDto Incoming);

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record CategoryShareDto(string Category, decimal Amount, decimal Percent);

public record MonthlyReportDto(
    int Year,
    int Month,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal Net,
    IReadOnlyList<CategoryShareDto> ExpensesByCategory,
    IReadOnlyList<CategoryShareDto> IncomeByCategory);
