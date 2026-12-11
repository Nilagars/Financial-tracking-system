namespace FinanceTracker.Api.Domain;

public enum CategoryType
{
    Income = 1,
    Expense = 2
}

public enum OperationKind
{
    Income = 1,
    Expense = 2,
    TransferOut = 3,
    TransferIn = 4
}
