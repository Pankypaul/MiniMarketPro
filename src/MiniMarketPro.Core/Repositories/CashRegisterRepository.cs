using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de sesiones de caja y movimientos.
/// </summary>
public interface ICashRegisterRepository : IRepository<CashRegister>
{
    Task<CashRegister?> GetOpenAsync(CancellationToken ct = default);
    Task<CashRegister?> GetByIdWithMovementsAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<CashRegister>> GetHistoryAsync(DateTime? from, DateTime? to, CancellationToken ct = default);
    Task AddMovementAsync(CashMovement movement, CancellationToken ct = default);
}

public class CashRegisterRepository : Repository<CashRegister>, ICashRegisterRepository
{
    public CashRegisterRepository(AppDbContext db) : base(db) { }

    public async Task<CashRegister?> GetOpenAsync(CancellationToken ct = default)
        => await Set.Include(c => c.Movements)
            .Include(c => c.OpenedByUser)
            .FirstOrDefaultAsync(c => c.Status == CashRegisterStatus.Open, ct);

    public async Task<CashRegister?> GetByIdWithMovementsAsync(int id, CancellationToken ct = default)
        => await Set.Include(c => c.Movements)
            .Include(c => c.OpenedByUser)
            .Include(c => c.ClosedByUser)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<CashRegister>> GetHistoryAsync(
        DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = Set.Include(c => c.OpenedByUser).AsNoTracking().AsQueryable();

        if (from.HasValue)
            query = query.Where(c => c.OpenedAt >= from.Value.Date);

        if (to.HasValue)
            query = query.Where(c => c.OpenedAt <= to.Value.Date.AddDays(1).AddTicks(-1));

        return await query.OrderByDescending(c => c.OpenedAt).ToListAsync(ct);
    }

    public async Task AddMovementAsync(CashMovement movement, CancellationToken ct = default)
    {
        Db.CashMovements.Add(movement);
        await Db.SaveChangesAsync(ct);
    }
}