namespace FinanceTracker.Api.Domain;

public static class CategorySeed
{
    public static readonly Category[] All =
    {
        new() { Id = 1, Name = "Зарплата",     Type = CategoryType.Income },
        new() { Id = 2, Name = "Подработка",   Type = CategoryType.Income },
        new() { Id = 3, Name = "Подарки",      Type = CategoryType.Income },
        new() { Id = 4, Name = "Продукты",     Type = CategoryType.Expense },
        new() { Id = 5, Name = "Транспорт",    Type = CategoryType.Expense },
        new() { Id = 6, Name = "Развлечения",  Type = CategoryType.Expense },
        new() { Id = 7, Name = "Жильё",        Type = CategoryType.Expense },
        new() { Id = 8, Name = "Здоровье",     Type = CategoryType.Expense },
        new() { Id = 9, Name = "Прочее",       Type = CategoryType.Expense },
    };
}
