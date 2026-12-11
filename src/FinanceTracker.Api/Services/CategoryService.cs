using FinanceTracker.Api.Data;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Services;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(CategoryType? type, CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CategoryRequest request, CancellationToken ct = default);
    Task<CategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public class CategoryService(AppDbContext db) : ICategoryService
{
    public Task<List<CategoryDto>> GetAllAsync(CategoryType? type, CancellationToken ct = default)
    {
        var query = db.Categories.AsNoTracking();
        if (type.HasValue)
            query = query.Where(c => c.Type == type.Value);

        return query.OrderBy(c => c.Type).ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Type))
            .ToListAsync(ct);
    }

    public async Task<CategoryDto> CreateAsync(CategoryRequest request, CancellationToken ct = default)
    {
        var name = NormalizeName(request);
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Type == request.Type, ct))
            throw new ConflictException($"Категория «{name}» этого типа уже существует.");

        var category = new Category { Name = name, Type = request.Type };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.Type);
    }

    public async Task<CategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken ct = default)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
                       ?? throw new NotFoundException($"Категория с id={id} не найдена.");

        var name = NormalizeName(request);

        if (await db.Categories.AnyAsync(c => c.Id != id && c.Name == name && c.Type == request.Type, ct))
            throw new ConflictException($"Категория «{name}» этого типа уже существует.");

        if (category.Type != request.Type && await HasOperationsAsync(id, ct))
            throw new ConflictException(
                $"Тип категории «{category.Name}» нельзя изменить: к ней привязаны операции.");

        category.Name = name;
        category.Type = request.Type;
        await db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.Type);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
                       ?? throw new NotFoundException($"Категория с id={id} не найдена.");
        if (await HasOperationsAsync(id, ct))
            throw new ConflictException(
                $"Категорию «{category.Name}» нельзя удалить: к ней привязаны операции.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }

    private Task<bool> HasOperationsAsync(int categoryId, CancellationToken ct) =>
        db.FinancialOperations.AnyAsync(o => o.CategoryId == categoryId, ct);

    private static string NormalizeName(CategoryRequest request)
    {
        var name = request.Name.Trim();
        if (name.Length == 0)
            throw new BusinessRuleException("Название категории не может быть пустым.");
        return name;
    }
}
