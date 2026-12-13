using MiniMarketPro.Data;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Línea de compra en el formulario de nueva compra (no persistida).
/// </summary>
/// <summary>
/// Línea del borrador de compra (registro general: cantidad, nombre, descripción y total).
/// </summary>
public class PurchaseDraftItem
{
    /// <summary>Producto del inventario asociado (opcional; las compras generales no lo usan).</summary>
    public int? ProductId { get; set; }

    /// <summary>Nombre del producto comprado.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Descripción breve (marca, presentación, tamaño…).</summary>
    public string Note { get; set; } = string.Empty;

    public int Quantity { get; set; } = 1;

    /// <summary>Total de la línea (lo escribe el usuario directamente).</summary>
    public decimal Total { get; set; }

    /// <summary>Costo unitario calculado (total / cantidad), para guardar en la base.</summary>
    public decimal UnitCost => Quantity > 0 ? Math.Round(Total / Quantity, 2) : Total;
}

/// <summary>
/// Borrador de compra enviado por la vista al servicio.
/// </summary>
public class PurchaseDraft
{
    public int? SupplierId { get; set; }
    public List<PurchaseDraftItem> Items { get; set; } = new();
    public string InvoiceNumber { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;

    public decimal Subtotal => Items.Sum(i => i.Total);
    public decimal Total => Subtotal; // Las compras se registran sin IVA por simplicidad
}

/// <summary>
/// Resultado de registrar una compra.
/// </summary>
public class PurchaseResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Purchase? Purchase { get; set; }
}

/// <summary>
/// Servicio de compras a proveedores: registra la compra y actualiza el stock.
/// </summary>
public interface IPurchaseService
{
    Task<PurchaseResult> RegisterPurchaseAsync(PurchaseDraft draft, CancellationToken ct = default);
    Task<Purchase?> GetWithItemsAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Purchase>> GetHistoryAsync(
        DateTime? from, DateTime? to, int? supplierId, string? term, CancellationToken ct = default);
}

public class PurchaseService : IPurchaseService
{
    private readonly IPurchaseRepository _purchases;
    private readonly IProductRepository _products;
    private readonly AppDbContext _db;
    private readonly ILogService _log;

    public PurchaseService(
        IPurchaseRepository purchases, IProductRepository products, AppDbContext db, ILogService log)
    {
        _purchases = purchases;
        _products = products;
        _db = db;
        _log = log;
    }

    public async Task<PurchaseResult> RegisterPurchaseAsync(PurchaseDraft draft, CancellationToken ct = default)
    {
        if (draft.Items.Count == 0)
            return new PurchaseResult { Success = false, Message = "La compra no tiene productos." };

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            var purchase = new Purchase
            {
                Number = await _db.GetNextPurchaseNumberAsync(ct),
                Date = DateTime.Now,
                SupplierId = draft.SupplierId,
                UserId = SessionContext.Instance.CurrentUser?.Id,
                InvoiceNumber = draft.InvoiceNumber ?? string.Empty,
                Subtotal = draft.Subtotal,
                Total = draft.Total,
                Notes = draft.Notes ?? string.Empty
            };

            _db.Purchases.Add(purchase);
            await _db.SaveChangesAsync(ct);

            foreach (var item in draft.Items)
            {
                // Compra general: se registra tal cual (nombre, descripción, cantidad y total),
                // sin modificar el inventario.
                _db.PurchaseItems.Add(new PurchaseItem
                {
                    PurchaseId = purchase.Id,
                    ProductId = item.ProductId,
                    Description = item.Description,
                    Note = item.Note,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    LineTotal = item.Total
                });
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _log.Info("Compras",
                $"Compra {purchase.Number} registrada por ${purchase.Total:N0} ({draft.Items.Count} ítems).");

            return new PurchaseResult { Success = true, Message = "Compra registrada correctamente.", Purchase = purchase };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            _log.Error("Compras", "Error al registrar la compra.", ex);
            return new PurchaseResult { Success = false, Message = $"Error al registrar la compra: {ex.Message}" };
        }
    }

    public async Task<Purchase?> GetWithItemsAsync(int id, CancellationToken ct = default)
        => await _purchases.GetWithItemsAsync(id, ct);

    public async Task<IReadOnlyList<Purchase>> GetHistoryAsync(
        DateTime? from, DateTime? to, int? supplierId, string? term, CancellationToken ct = default)
        => await _purchases.SearchAsync(from, to, supplierId, term, ct);
}