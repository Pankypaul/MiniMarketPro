using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de gestión de inventario (productos y categorías).
/// </summary>
public interface IProductService
{
    Task<IReadOnlyList<Product>> GetInventoryAsync(string? term, int? categoryId, bool? onlyActive, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Product> CreateAsync(Product product, CancellationToken ct = default);
    Task<bool> UpdateAsync(Product product, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<Product> DuplicateAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default);
    Task<int> GetTotalCountAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default);
    Task<Category> SaveCategoryAsync(Category category, CancellationToken ct = default);
    Task<bool> DeleteCategoryAsync(int id, CancellationToken ct = default);
    Task<Product> AddStockAsync(int productId, int quantity, CancellationToken ct = default);
    Task<bool> RemoveStockAsync(int productId, int quantity, CancellationToken ct = default);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _products;
    private readonly AppDbContext _db;
    private readonly ILogService _log;

    public ProductService(IProductRepository products, AppDbContext db, ILogService log)
    {
        _products = products;
        _db = db;
        _log = log;
    }

    public async Task<IReadOnlyList<Product>> GetInventoryAsync(
        string? term, int? categoryId, bool? onlyActive, CancellationToken ct = default)
        => await _products.SearchAsync(term, categoryId, onlyActive, ct);

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _products.GetWithCategoryAsync(id, ct);

    public async Task<Product> CreateAsync(Product product, CancellationToken ct = default)
    {
        product.CreatedAt = DateTime.Now;
        product.UpdatedAt = DateTime.Now;

        await _products.AddAsync(product, ct);
        _log.Info("Inventario", $"Producto '{product.Name}' ({product.Code}) creado.");
        return product;
    }

    public async Task<bool> UpdateAsync(Product product, CancellationToken ct = default)
    {
        var existing = await _products.GetByIdAsync(product.Id, ct);
        if (existing is null) return false;

        existing.Code = product.Code;
        existing.Barcode = product.Barcode;
        existing.Name = product.Name;
        existing.CategoryId = product.CategoryId;
        existing.Brand = product.Brand;
        existing.PurchasePrice = product.PurchasePrice;
        existing.SalePrice = product.SalePrice;
        existing.Stock = product.Stock;
        existing.MinStock = product.MinStock;
        existing.TaxRate = product.TaxRate;
        existing.ImagePath = product.ImagePath;
        existing.IsActive = product.IsActive;
        existing.UpdatedAt = DateTime.Now;

        _products.Update(existing);
        await _products.SaveChangesAsync(ct);

        _log.Info("Inventario", $"Producto '{existing.Name}' ({existing.Code}) actualizado.");
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null) return false;

        _products.Remove(product);
        await _products.SaveChangesAsync(ct);

        _log.Info("Inventario", $"Producto '{product.Name}' ({product.Code}) eliminado.");
        return true;
    }

    /// <summary>
    /// Crea una copia de un producto existente (con código nuevo sugerido).
    /// </summary>
    public async Task<Product> DuplicateAsync(int id, CancellationToken ct = default)
    {
        var source = await _products.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException("El producto a duplicar no existe.");

        var copy = new Product
        {
            Code = await GenerateCopyCodeAsync(source.Code, ct),
            Barcode = null, // El código de barras debe ser único
            Name = source.Name + " (copia)",
            CategoryId = source.CategoryId,
            Brand = source.Brand,
            PurchasePrice = source.PurchasePrice,
            SalePrice = source.SalePrice,
            Stock = source.Stock,
            MinStock = source.MinStock,
            TaxRate = source.TaxRate,
            ImagePath = source.ImagePath,
            IsActive = source.IsActive,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        await _products.AddAsync(copy, ct);
        _log.Info("Inventario", $"Producto '{source.Code}' duplicado como '{copy.Code}'.");
        return copy;
    }

    private async Task<string> GenerateCopyCodeAsync(string baseCode, CancellationToken ct)
    {
        var root = baseCode.Length > 3 ? baseCode[..3] : baseCode;
        for (var i = 2; i < 100; i++)
        {
            var candidate = $"{root}-CP{i:00}";
            if (!await _products.CodeExistsAsync(candidate, ct: ct))
                return candidate;
        }
        return $"{root}-CP{DateTime.Now:HHmmss}";
    }

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(CancellationToken ct = default)
        => await _products.GetLowStockAsync(ct);

    public async Task<int> GetTotalCountAsync(CancellationToken ct = default)
        => await _products.GetTotalCountAsync(ct);

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default)
        => await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<Category> SaveCategoryAsync(Category category, CancellationToken ct = default)
    {
        var existing = await _db.Categories.FirstOrDefaultAsync(c => c.Id == category.Id, ct);
        if (existing is null)
        {
            _db.Categories.Add(category);
        }
        else
        {
            existing.Name = category.Name;
            existing.Description = category.Description;
            existing.IsActive = category.IsActive;
            _db.Categories.Update(existing);
            category = existing;
        }

        await _db.SaveChangesAsync(ct);
        return category;
    }

    public async Task<bool> DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null) return false;

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>Suma unidades al stock de un producto.</summary>
    public async Task<Product> AddStockAsync(int productId, int quantity, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(productId, ct)
            ?? throw new InvalidOperationException("El producto no existe.");

        product.Stock += quantity;
        product.UpdatedAt = DateTime.Now;

        _products.Update(product);
        await _products.SaveChangesAsync(ct);
        return product;
    }

    /// <summary>Descuenta unidades del stock (sin permitir stock negativo).</summary>
    public async Task<bool> RemoveStockAsync(int productId, int quantity, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(productId, ct);
        if (product is null || product.Stock < quantity) return false;

        product.Stock -= quantity;
        product.UpdatedAt = DateTime.Now;

        _products.Update(product);
        await _products.SaveChangesAsync(ct);
        return true;
    }
}