using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de productos con consultas específicas de inventario.
/// </summary>
public interface IProductRepository : IRepository<Product>
{
    Task<IReadOnlyList<Product>> SearchAsync(string? term, int? categoryId, bool? onlyActive, CancellationToken ct = default);
    Task<Product?> GetWithCategoryAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, int? excludeId = null, CancellationToken ct = default);
    Task<bool> BarcodeExistsAsync(string barcode, int? excludeId = null, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<int> GetTotalCountAsync(CancellationToken ct = default);
}

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Product>> SearchAsync(
        string? term, int? categoryId, bool? onlyActive, CancellationToken ct = default)
    {
        var query = Set.Include(p => p.Category).AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(p =>
                EF.Functions.Like(p.Name, $"%{t}%") ||
                EF.Functions.Like(p.Code, $"%{t}%") ||
                (p.Barcode != null && EF.Functions.Like(p.Barcode, $"%{t}%")) ||
                EF.Functions.Like(p.Brand, $"%{t}%"));
        }

        // Defensa en profundidad: un Id <= 0 significa "sin filtro de categoría".
        if (categoryId is > 0)
            query = query.Where(p => p.CategoryId == categoryId);

        if (onlyActive.HasValue)
            query = query.Where(p => p.IsActive == onlyActive.Value);

        return await query.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<Product?> GetWithCategoryAsync(int id, CancellationToken ct = default)
        => await Set.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default)
        => await Set.Include(p => p.Category)
            .Where(p => p.IsActive && (p.Stock <= 0 || p.Stock <= p.MinStock))
            .OrderBy(p => p.Stock)
            .ToListAsync(ct);

    public async Task<bool> CodeExistsAsync(string code, int? excludeId = null, CancellationToken ct = default)
        => await Set.AnyAsync(p => p.Code == code && (excludeId == null || p.Id != excludeId), ct);

    public async Task<bool> BarcodeExistsAsync(string barcode, int? excludeId = null, CancellationToken ct = default)
        => await Set.AnyAsync(p => p.Barcode == barcode && (excludeId == null || p.Id != excludeId), ct);

    public async Task<IReadOnlyList<Product>> GetByBarcodeAsync(string barcode, CancellationToken ct = default)
        => await Set.Include(p => p.Category)
            .Where(p => p.Barcode == barcode)
            .ToListAsync(ct);

    public async Task<int> GetTotalCountAsync(CancellationToken ct = default)
        => await Set.CountAsync(ct);
}