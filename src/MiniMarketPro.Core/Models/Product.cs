using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketPro.Models;

/// <summary>
/// Producto del inventario.
/// </summary>
public class Product
{
    public int Id { get; set; }

    /// <summary>Código interno del producto (SKU).</summary>
    [Required, MaxLength(40)]
    public string Code { get; set; } = string.Empty;

    /// <summary>Código de barras del producto (EAN-13 u otro).</summary>
    [MaxLength(60)]
    public string? Barcode { get; set; }

    /// <summary>Nombre o descripción del producto.</summary>
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public int? CategoryId { get; set; }

    /// <summary>Categoría a la que pertenece el producto.</summary>
    public Category? Category { get; set; }

    [MaxLength(80)]
    public string Brand { get; set; } = string.Empty;

    /// <summary>Precio de compra (costo).</summary>
    [Range(0, double.MaxValue)]
    public decimal PurchasePrice { get; set; }

    /// <summary>Precio de venta al público.</summary>
    [Range(0, double.MaxValue)]
    public decimal SalePrice { get; set; }

    /// <summary>Stock actual en unidades.</summary>
    public int Stock { get; set; }

    /// <summary>Stock mínimo antes de generar una alerta.</summary>
    public int MinStock { get; set; } = 5;

    /// <summary>Tasa de IVA aplicada (ej. 19 para 19%).</summary>
    [Range(0, 100)]
    public decimal TaxRate { get; set; } = 19m;

    /// <summary>Ruta de la imagen del producto (opcional).</summary>
    [MaxLength(300)]
    public string? ImagePath { get; set; }

    /// <summary>Estado del producto (activo/inactivo).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // Propiedades calculadas (no se persisten)
    [NotMapped]
    public decimal MarginAmount => SalePrice - PurchasePrice;

    [NotMapped]
    public decimal MarginPercent => PurchasePrice > 0
        ? Math.Round((SalePrice - PurchasePrice) / PurchasePrice * 100m, 2)
        : 0m;

    [NotMapped]
    public StockLevel StockStatus => Stock <= 0 ? StockLevel.Out
        : Stock <= MinStock ? StockLevel.Low
        : StockLevel.Ok;

    [NotMapped]
    public bool IsLowStock => StockStatus != StockLevel.Ok;

    [NotMapped]
    public string CategoryName => Category?.Name ?? "Sin categoría";

    [NotMapped]
    public string StatusName => IsActive ? "Activo" : "Inactivo";
}