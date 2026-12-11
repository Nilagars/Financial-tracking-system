namespace FinanceTracker.Api.Infrastructure;

public static class Money
{
    public static void EnsurePositive(decimal amount)
    {
        if (amount <= 0)
            throw new BusinessRuleException("Сумма операции должна быть строго положительной.");
        EnsureScale(amount);
    }

    public static void EnsureNonNegative(decimal amount)
    {
        if (amount < 0)
            throw new BusinessRuleException("Сумма не может быть отрицательной.");
        EnsureScale(amount);
    }

    private static void EnsureScale(decimal amount)
    {
        if (decimal.Round(amount, 2) != amount)
            throw new BusinessRuleException("Сумма не может содержать более двух знаков после запятой.");
    }
}
