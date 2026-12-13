using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketPro.Models;

/// <summary>
/// Compra de mercadería a un proveedor (actualiza el stock).
/// </summary>
public class Purchase
{
    public int Id { get; set; }

    /// <summary>Número interno de la compra (ej. C-000045).</summary>
    [Required, MaxLength(20)]
    public string Number { get; set; } = string.Empty;

    public DateTime Date { get; set; } = DateTime.Now;

    public int? SupplierId { get; set; }

    /// <summary>Proveedor al que se compró.</summary>
    public Supplier? Supplier { get; set; }

    public int? UserId { get; set; }

    /// <summary>Usuario que registró la compra.</summary>
    public User? User { get; set; }

    /// <summary>Número de boleta o factura del proveedor.</summary>
    [MaxLength(60)]
    public string InvoiceNumber { get; set; } = string.Empty;

    /// <summary>Suma de subtotales de las líneas.</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Costo total de la compra.</summary>
    public decimal Total { get; set; }

    [MaxLength(300)]
    public string Notes { get; set; } = string.Empty;

    /// <summary>Líneas de detalle de la compra.</summary>
    public ICollection<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();

    [NotMapped]
    public string SupplierName => Supplier?.Name ?? "—";

    [NotMapped]
    public string UserName => User?.FullName ?? "—";
}

/// <summary>
/// Línea de detalle de una compra (registro general: no requiere producto del inventario).
/// </summary>
public class PurchaseItem
{
    public int Id { get; set; }

    public int PurchaseId { get; set; }

    /// <summary>Compra a la que pertenece esta línea.</summary>
    public Purchase? Purchase { get; set; }

    public int? ProductId { get; set; }

    /// <summary>Producto comprado (opcional en las compras generales).</summary>
    public Product? Product { get; set; }

    /// <summary>Nombre del producto comprado.</summary>
    [MaxLength(150)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Descripción breve del producto (marca, presentación, etc.).</summary>
    [MaxLength(250)]
    public string? Note { get; set; }

    public int Quantity { get; set; }

    /// <summary>Costo unitario (calculado a partir del total de la línea).</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Total de la línea.</summary>
    public decimal LineTotal { get; set; }
}