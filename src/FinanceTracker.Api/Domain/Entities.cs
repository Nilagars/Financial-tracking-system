namespace FinanceTracker.Api.Domain;

public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public List<Account> Accounts { get; set; } = new();
}

public class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public List<FinancialOperation> Operations { get; set; } = new();
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CategoryType Type { get; set; }

    public List<FinancialOperation> Operations { get; set; } = new();
}

public class FinancialOperation
{
    public int Id { get; set; }

    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public OperationKind Kind { get; set; }
    public decimal Amount { get; set; }

    public DateTime Date { get; set; }
    public string? Comment { get; set; }
    public Guid? TransferId { get; set; }
}
