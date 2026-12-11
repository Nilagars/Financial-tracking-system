using System.ComponentModel.DataAnnotations;
using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Dtos;

public class CreateUserRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;
}

public class CreateAccountRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    public int UserId { get; set; }

    public decimal InitialBalance { get; set; }
}

public class CategoryRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    public CategoryType Type { get; set; }
}

public class MoneyOperationRequest
{
    public int AccountId { get; set; }
    public int CategoryId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Amount { get; set; }

    public DateTime? Date { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }
}

public class TransferRequest
{
    public int FromAccountId { get; set; }
    public int ToAccountId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Amount { get; set; }

    public DateTime? Date { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }
}

public class OperationQuery
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? AccountId { get; set; }
    public int? CategoryId { get; set; }
    public int? UserId { get; set; }
    public OperationKind? Kind { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
