using FinanceTracker.Api.Data;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Services;

public interface IUserService
{
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<List<UserDto>> GetAllAsync(CancellationToken ct = default);
}

public class UserService(AppDbContext db) : IUserService
{
    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var first = request.FirstName.Trim();
        var last = request.LastName.Trim();
        if (first.Length == 0 || last.Length == 0)
            throw new BusinessRuleException("Имя и фамилия не могут быть пустыми.");

        if (await db.Users.AnyAsync(u => u.FirstName == first && u.LastName == last, ct))
            throw new ConflictException($"Пользователь «{first} {last}» уже существует.");

        var user = new User { FirstName = first, LastName = last };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return new UserDto(user.Id, user.FirstName, user.LastName);
    }

    public Task<List<UserDto>> GetAllAsync(CancellationToken ct = default) =>
        db.Users.AsNoTracking()
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Select(u => new UserDto(u.Id, u.FirstName, u.LastName))
            .ToListAsync(ct);
}
