using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketPro.Models;

/// <summary>
/// Venta realizada en el punto de venta (caja).
/// </summary>
public class Sale
{
    public int Id { get; set; }

    /// <summary>Número de comprobante (ej. V-000123).</summary>
    [Required, MaxLength(20)]
    public string Number { get; set; } = string.Empty;

    /// <summary>Fecha y hora de la venta.</summary>
    public DateTime Date { get; set; } = DateTime.Now;

    public int? UserId { get; set; }

    /// <summary>Usuario (cajero o administrador) que registró la venta.</summary>
    public User? User { get; set; }

    public int? CustomerId { get; set; }

    /// <summary>Cliente asociado a la venta (opcional).</summary>
    public Customer? Customer { get; set; }

    /// <summary>Suma de los subtotales de las líneas (sin descuento global ni IVA).</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Descuento aplicado al total de la venta.</summary>
    public decimal Discount { get; set; }

    /// <summary>Monto total de IVA incluido en la venta.</summary>
    public decimal TaxTotal { get; set; }

    /// <summary>Total a pagar (subtotal - descuento).</summary>
    public decimal Total { get; set; }

    /// <summary>Método de pago utilizado.</summary>
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    /// <summary>Monto recibido del cliente.</summary>
    public decimal AmountPaid { get; set; }

    /// <summary>Vuelto entregado al cliente.</summary>
    public decimal Change { get; set; }

    /// <summary>Estado de la venta (completada o anulada).</summary>
    public SaleStatus Status { get; set; } = SaleStatus.Completed;

    /// <summary>Ganancia total de la venta (precio venta - costo).</summary>
    public decimal Profit { get; set; }

    [MaxLength(300)]
    public string Notes { get; set; } = string.Empty;

    /// <summary>Líneas de detalle de la venta.</summary>
    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();

    // Propiedades calculadas (no se persisten)
    [NotMapped]
    public string PaymentMethodName => PaymentMethod switch
    {
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.DebitCard or PaymentMethod.CreditCard or PaymentMethod.Card => "Tarjeta",
        PaymentMethod.Transfer => "Transferencia",
        PaymentMethod.Qr => "QR",
        _ => PaymentMethod.ToString()
    };

    [NotMapped]
    public string StatusName => Status == SaleStatus.Annulled ? "Anulada" : "Completada";

    [NotMapped]
    public string UserName => User?.FullName ?? "—";

    [NotMapped]
    public string CustomerName => Customer?.Name ?? "Cliente general";
}

/// <summary>
/// Línea de detalle de una venta (producto vendido).
/// </summary>
public class SaleItem
{
    public int Id { get; set; }

    public int SaleId { get; set; }

    /// <summary>Venta a la que pertenece esta línea.</summary>
    public Sale? Sale { get; set; }

    public int? ProductId { get; set; }

    /// <summary>Producto vendido.</summary>
    public Product? Product { get; set; }

    /// <summary>Descripción congelada al momento de la venta.</summary>
    [MaxLength(150)]
    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; }

    /// <summary>Precio unitario de venta (congelado).</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Costo unitario (congelado) para el cálculo de ganancia.</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Descuento aplicado sobre la línea.</summary>
    public decimal LineDiscount { get; set; }

    /// <summary>Total de la línea ((precio * cantidad) - descuento).</summary>
    public decimal LineTotal { get; set; }

    /// <summary>Ganancia de la línea ((precio - costo) * cantidad - descuento).</summary>
    public decimal LineProfit { get; set; }
}