using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de usuarios del sistema.
/// </summary>
public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListOrderedAsync(CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, int? excludeId = null, CancellationToken ct = default);
}

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(AppDbContext db) : base(db) { }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
        => await Set.FirstOrDefaultAsync(u => u.Username == username, ct);

    public async Task<IReadOnlyList<User>> ListOrderedAsync(CancellationToken ct = default)
        => await Set.AsNoTracking().OrderBy(u => u.FullName).ToListAsync(ct);

    public async Task<bool> UsernameExistsAsync(string username, int? excludeId = null, CancellationToken ct = default)
        => await Set.AnyAsync(u => u.Username == username && (excludeId == null || u.Id != excludeId), ct);
}