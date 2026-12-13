using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de clientes.
/// </summary>
public interface ICustomerRepository : IRepository<Customer>
{
    Task<IReadOnlyList<Customer>> SearchAsync(string? term, bool? onlyActive, CancellationToken ct = default);
    Task<Customer?> GetWithSalesAsync(int id, CancellationToken ct = default);
    Task<decimal> GetTotalPurchasedAsync(int customerId, CancellationToken ct = default);
}

public class CustomerRepository : Repository<Customer>, ICustomerRepository
{
    public CustomerRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Customer>> SearchAsync(string? term, bool? onlyActive, CancellationToken ct = default)
    {
        var query = Set.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(c =>
                EF.Functions.Like(c.Name, $"%{t}%") ||
                (c.Rut != null && EF.Functions.Like(c.Rut, $"%{t}%")) ||
                (c.Phone != null && EF.Functions.Like(c.Phone, $"%{t}%")));
        }

        if (onlyActive.HasValue)
            query = query.Where(c => c.IsActive == onlyActive.Value);

        return await query.OrderBy(c => c.Name).ToListAsync(ct);
    }

    public async Task<Customer?> GetWithSalesAsync(int id, CancellationToken ct = default)
        => await Set.Include(c => c.Sales.OrderByDescending(s => s.Date))
            .ThenInclude(s => s.Items)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<decimal> GetTotalPurchasedAsync(int customerId, CancellationToken ct = default)
    {
        // SQLite (EF Core 8) no traduce SUM de decimales: se agrega en memoria.
        var totales = await Db.Sales
            .Where(s => s.CustomerId == customerId && s.Status == SaleStatus.Completed)
            .Select(s => s.Total)
            .ToListAsync(ct);

        return totales.Sum();
    }
}

/// <summary>
/// Repositorio de proveedores.
/// </summary>
public interface ISupplierRepository : IRepository<Supplier>
{
    Task<IReadOnlyList<Supplier>> SearchAsync(string? term, bool? onlyActive, CancellationToken ct = default);
    Task<Supplier?> GetWithPurchasesAsync(int id, CancellationToken ct = default);
}

public class SupplierRepository : Repository<Supplier>, ISupplierRepository
{
    public SupplierRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Supplier>> SearchAsync(string? term, bool? onlyActive, CancellationToken ct = default)
    {
        var query = Set.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(s =>
                EF.Functions.Like(s.Name, $"%{t}%") ||
                EF.Functions.Like(s.Company, $"%{t}%") ||
                (s.Phone != null && EF.Functions.Like(s.Phone, $"%{t}%")));
        }

        if (onlyActive.HasValue)
            query = query.Where(s => s.IsActive == onlyActive.Value);

        return await query.OrderBy(s => s.Name).ToListAsync(ct);
    }

    public async Task<Supplier?> GetWithPurchasesAsync(int id, CancellationToken ct = default)
        => await Set.Include(s => s.Purchases.OrderByDescending(p => p.Date))
            .FirstOrDefaultAsync(s => s.Id == id, ct);
}