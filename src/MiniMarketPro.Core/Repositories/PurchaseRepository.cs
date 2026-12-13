using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de compras a proveedores.
/// </summary>
public interface IPurchaseRepository : IRepository<Purchase>
{
    Task<Purchase?> GetWithItemsAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Purchase>> SearchAsync(
        DateTime? from, DateTime? to, int? supplierId, string? term, CancellationToken ct = default);
}

public class PurchaseRepository : Repository<Purchase>, IPurchaseRepository
{
    public PurchaseRepository(AppDbContext db) : base(db) { }

    public async Task<Purchase?> GetWithItemsAsync(int id, CancellationToken ct = default)
        => await Set
            .Include(p => p.Items).ThenInclude(i => i.Product)
            .Include(p => p.Supplier)
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Purchase>> SearchAsync(
        DateTime? from, DateTime? to, int? supplierId, string? term, CancellationToken ct = default)
    {
        var query = Set
            .Include(p => p.Items)
            .Include(p => p.Supplier)
            .Include(p => p.User)
            .AsNoTracking()
            .AsQueryable();

        if (from.HasValue)
            query = query.Where(p => p.Date >= from.Value.Date);

        if (to.HasValue)
            query = query.Where(p => p.Date <= to.Value.Date.AddDays(1).AddTicks(-1));

        if (supplierId.HasValue)
            query = query.Where(p => p.SupplierId == supplierId);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(p =>
                EF.Functions.Like(p.Number, $"%{t}%") ||
                (p.InvoiceNumber != null && EF.Functions.Like(p.InvoiceNumber, $"%{t}%")) ||
                p.Items.Any(i => EF.Functions.Like(i.Description, $"%{t}%")));
        }

        return await query.OrderByDescending(p => p.Date).ToListAsync(ct);
    }
}