using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

/// <summary>Alerta de inventario para mostrar en el panel de notificaciones.</summary>
public class StockAlert
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Stock { get; set; }
    public int MinStock { get; set; }
    public StockLevel Level { get; set; }

    public string Message => Level switch
    {
        StockLevel.Out => $"¡Sin stock! {ProductName} ({Code})",
        StockLevel.Low => $"Stock bajo: {ProductName} ({Code}) — quedan {Stock} de {MinStock}",
        _ => string.Empty
    };

    public string LevelName => Level switch
    {
        StockLevel.Out => "Crítico",
        StockLevel.Low => "Advertencia",
        _ => "Normal"
    };
}

/// <summary>
/// Servicio de alertas de inventario (stock bajo y sin stock).
/// </summary>
public interface IAlertService
{
    Task<IReadOnlyList<StockAlert>> GetAlertsAsync(CancellationToken ct = default);
}

public class AlertService : IAlertService
{
    private readonly IProductService _products;

    public AlertService(IProductService products) => _products = products;

    public async Task<IReadOnlyList<StockAlert>> GetAlertsAsync(CancellationToken ct = default)
    {
        var lowStock = await _products.GetLowStockAsync(ct);

        return lowStock
            .Select(p => new StockAlert
            {
                ProductId = p.Id,
                ProductName = p.Name,
                Code = p.Code,
                Stock = p.Stock,
                MinStock = p.MinStock,
                Level = p.StockStatus
            })
            .OrderBy(a => a.Level == StockLevel.Out ? 0 : 1)
            .ThenBy(a => a.Stock)
            .ToList();
    }
}