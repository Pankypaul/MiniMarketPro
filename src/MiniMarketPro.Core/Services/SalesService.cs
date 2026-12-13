using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Línea del carrito de compras (no persistida; se transforma en SaleItem al confirmar).
/// Implementa INotifyPropertyChanged para que la tabla del carrito se actualice
/// en pantalla al cambiar la cantidad o el descuento.
/// </summary>
public class CartItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private int _quantity = 1;
    private decimal _lineDiscount;

    public int ProductId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (_quantity == value) return;
            _quantity = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
            OnPropertyChanged(nameof(LineProfit));
        }
    }

    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public int AvailableStock { get; set; }

    public decimal LineDiscount
    {
        get => _lineDiscount;
        set
        {
            if (_lineDiscount == value) return;
            _lineDiscount = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
            OnPropertyChanged(nameof(LineProfit));
        }
    }

    /// <summary>Tasa de IVA del producto (ej. 19). Los precios en Chile incluyen IVA.</summary>
    public decimal TaxRate { get; set; } = 19m;

    public decimal LineTotal => Math.Max(0m, UnitPrice * Quantity - LineDiscount);
    public decimal LineProfit => Math.Max(0m, (UnitPrice - UnitCost) * Quantity - LineDiscount);

    /// <summary>IVA incluido en esta línea (informativo).</summary>
    public decimal LineTax => TaxRate <= 0 ? 0m : Math.Round(LineTotal * (TaxRate / (100m + TaxRate)), 2);

    private void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>
/// Borrador de venta enviado por el punto de venta al servicio.
/// </summary>
public class SaleDraft
{
    public List<CartItem> Items { get; set; } = new();
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal AmountPaid { get; set; }
    public int? CustomerId { get; set; }
    public decimal Discount { get; set; }
    public string Notes { get; set; } = string.Empty;

    public decimal Subtotal => Items.Sum(i => i.UnitPrice * i.Quantity);
    public decimal ItemsDiscount => Items.Sum(i => i.LineDiscount);

    /// <summary>
    /// IVA total incluido en la venta (informativo). Se prorratea el descuento global.
    /// </summary>
    public decimal TaxTotal
    {
        get
        {
            var gross = Items.Sum(i => i.LineTax);
            if (Subtotal - ItemsDiscount <= 0m) return 0m;

            var ratio = Total / (Subtotal - ItemsDiscount);
            return Math.Round(gross * ratio, 2);
        }
    }

    /// <summary>Total a pagar = subtotal - descuentos de línea - descuento global.</summary>
    public decimal Total => Math.Max(0m, Subtotal - ItemsDiscount - Discount);

    /// <summary>Ganancia estimada = suma de ganancias de línea - descuento global.</summary>
    public decimal EstimatedProfit => Items.Sum(i => i.LineProfit) - Discount;
}

/// <summary>
/// Resultado de confirmar una venta.
/// </summary>
public class SaleResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Sale? Sale { get; set; }
}

/// <summary>
/// Servicio de punto de venta: creación de ventas, anulación y consultas.
/// </summary>
public interface ISalesService
{
    Task<SaleResult> CreateSaleAsync(SaleDraft draft, CancellationToken ct = default);
    Task<bool> AnnulSaleAsync(int saleId, CancellationToken ct = default);
    Task<Sale?> GetSaleWithItemsAsync(int saleId, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetHistoryAsync(
        DateTime? from, DateTime? to, int? userId, PaymentMethod? payment,
        SaleStatus? status, string? term, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetRecentAsync(int count, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetTodayAsync(CancellationToken ct = default);
    Task<string> BuildTicketTextAsync(Sale sale, BusinessSettings settings, CancellationToken ct = default);
}

public class SalesService : ISalesService
{
    private readonly ISaleRepository _sales;
    private readonly IProductRepository _products;
    private readonly AppDbContext _db;
    private readonly ILogService _log;

    public SalesService(ISaleRepository sales, IProductRepository products, AppDbContext db, ILogService log)
    {
        _sales = sales;
        _products = products;
        _db = db;
        _log = log;
    }

    /// <summary>
    /// Registra una venta completa: crea la cabecera y el detalle, descuenta stock
    /// y calcula totales y ganancias. Todo dentro de una transacción.
    /// </summary>
    public async Task<SaleResult> CreateSaleAsync(SaleDraft draft, CancellationToken ct = default)
    {
        if (draft.Items.Count == 0)
            return new SaleResult { Success = false, Message = "El carrito está vacío." };

        if (draft.PaymentMethod == PaymentMethod.Cash && draft.AmountPaid < draft.Total)
            return new SaleResult { Success = false, Message = "El monto recibido es menor al total de la venta." };

        // 1) Validar stock disponible para cada línea
        foreach (var item in draft.Items)
        {
            var product = await _products.GetByIdAsync(item.ProductId, ct);
            if (product is null || !product.IsActive)
                return new SaleResult { Success = false, Message = $"El producto '{item.Description}' ya no está disponible." };

            if (product.Stock < item.Quantity)
                return new SaleResult
                {
                    Success = false,
                    Message = $"Stock insuficiente de '{product.Name}'. Disponible: {product.Stock}."
                };
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            // 2) Cabecera de la venta
            var number = await _db.GetNextSaleNumberAsync(ct);
            var change = draft.PaymentMethod == PaymentMethod.Cash
                ? Math.Max(0m, draft.AmountPaid - draft.Total)
                : 0m;

            var sale = new Sale
            {
                Number = number,
                Date = DateTime.Now,
                UserId = SessionContext.Instance.CurrentUser?.Id,
                CustomerId = draft.CustomerId,
                Subtotal = draft.Subtotal,
                Discount = draft.Discount + draft.ItemsDiscount,
                TaxTotal = draft.TaxTotal,
                Total = draft.Total,
                PaymentMethod = draft.PaymentMethod,
                AmountPaid = draft.PaymentMethod == PaymentMethod.Cash ? draft.AmountPaid : draft.Total,
                Change = change,
                Status = SaleStatus.Completed,
                Profit = draft.EstimatedProfit,
                Notes = draft.Notes ?? string.Empty
            };

            _db.Sales.Add(sale);
            await _db.SaveChangesAsync(ct);

            // 3) Detalle + descuento de stock
            foreach (var item in draft.Items)
            {
                _db.SaleItems.Add(new SaleItem
                {
                    SaleId = sale.Id,
                    ProductId = item.ProductId,
                    Description = item.Description,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    UnitCost = item.UnitCost,
                    LineDiscount = item.LineDiscount,
                    LineTotal = item.LineTotal,
                    LineProfit = item.LineProfit
                });

                var product = await _products.GetByIdAsync(item.ProductId, ct);
                if (product is not null)
                {
                    product.Stock -= item.Quantity;
                    product.UpdatedAt = DateTime.Now;
                    _products.Update(product);
                }
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _log.Info("Ventas",
                $"Venta {sale.Number} registrada por ${sale.Total:N0} ({sale.PaymentMethodName}), ganancia ${sale.Profit:N0}.");

            return new SaleResult { Success = true, Message = "Venta registrada correctamente.", Sale = sale };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            _log.Error("Ventas", "Error al registrar la venta.", ex);
            return new SaleResult { Success = false, Message = $"Error al registrar la venta: {ex.Message}" };
        }
    }

    /// <summary>
    /// Anula una venta completada: marca la venta como anulada y devuelve el stock.
    /// </summary>
    public async Task<bool> AnnulSaleAsync(int saleId, CancellationToken ct = default)
    {
        var sale = await _sales.GetWithItemsAsync(saleId, ct);
        if (sale is null || sale.Status == SaleStatus.Annulled) return false;

        sale.Status = SaleStatus.Annulled;

        foreach (var item in sale.Items)
        {
            if (item.ProductId is null) continue;

            var product = await _products.GetByIdAsync(item.ProductId.Value, ct);
            if (product is not null)
            {
                product.Stock += item.Quantity; // Devolver stock
                product.UpdatedAt = DateTime.Now;
                _products.Update(product);
            }
        }

        _sales.Update(sale);
        await _sales.SaveChangesAsync(ct);

        _log.Warning("Ventas", $"Venta {sale.Number} anulada (stock devuelto).");
        return true;
    }

    public async Task<Sale?> GetSaleWithItemsAsync(int saleId, CancellationToken ct = default)
        => await _sales.GetWithItemsAsync(saleId, ct);

    public async Task<IReadOnlyList<Sale>> GetHistoryAsync(
        DateTime? from, DateTime? to, int? userId, PaymentMethod? payment,
        SaleStatus? status, string? term, CancellationToken ct = default)
        => await _sales.SearchAsync(from, to, userId, payment, status, term, ct);

    public async Task<IReadOnlyList<Sale>> GetRecentAsync(int count, CancellationToken ct = default)
        => await _sales.GetRecentAsync(count, ct);

    public async Task<IReadOnlyList<Sale>> GetTodayAsync(CancellationToken ct = default)
        => await _sales.GetTodayAsync(ct);

    /// <summary>
    /// Construye el texto plano del ticket para impresoras térmicas de 80 mm.
    /// </summary>
    public async Task<string> BuildTicketTextAsync(Sale sale, BusinessSettings settings, CancellationToken ct = default)
    {
        var full = await _sales.GetWithItemsAsync(sale.Id, ct) ?? sale;
        var width = 40; // caracteres por línea en una impresora de 80 mm con fuente 11px aprox.

        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Center(settings.BusinessName, width));
        if (!string.IsNullOrWhiteSpace(settings.Rut))
            sb.AppendLine(Center($"RUT: {settings.Rut}", width));
        if (!string.IsNullOrWhiteSpace(settings.Address))
            sb.AppendLine(Center(settings.Address, width));
        if (!string.IsNullOrWhiteSpace(settings.Phone))
            sb.AppendLine(Center($"Fono: {settings.Phone}", width));
        sb.AppendLine(new string('-', width));
        sb.AppendLine(Center("TICKET DE VENTA", width));
        sb.AppendLine($"N°: {full.Number}");
        sb.AppendLine($"Fecha: {full.Date:dd-MM-yyyy HH:mm}");
        sb.AppendLine($"Cajero: {full.User?.FullName ?? SessionContext.Instance.DisplayName}");
        sb.AppendLine(new string('-', width));
        sb.AppendLine("CANT  DESCRIPCIÓN            TOTAL");
        sb.AppendLine(new string('-', width));

        foreach (var item in full.Items)
        {
            sb.AppendLine($"{item.Quantity,3} x {Truncate(item.Description, 22),-22} {item.LineTotal,10:N0}");
        }

        sb.AppendLine(new string('-', width));
        sb.AppendLine($"{"SUBTOTAL",-28}{full.Subtotal,12:N0}");
        if (full.Discount > 0)
            sb.AppendLine($"{"DESCUENTO",-28}{full.Discount,12:N0}");
        sb.AppendLine($"{"TOTAL",-28}{full.Total,12:N0}");
        sb.AppendLine($"Método de pago: {full.PaymentMethodName}");
        if (full.PaymentMethod == PaymentMethod.Cash)
        {
            sb.AppendLine($"{"RECIBIDO",-28}{full.AmountPaid,12:N0}");
            sb.AppendLine($"{"VUELTO",-28}{full.Change,12:N0}");
        }
        sb.AppendLine(new string('-', width));
        sb.AppendLine(Center(settings.TicketFooter, width));
        sb.AppendLine(Center("MiniMarket Pro · www.minimarketpro.cl", width));
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine(".");
        return sb.ToString();
    }

    private static string Center(string text, int width)
    {
        if (string.IsNullOrEmpty(text)) return new string(' ', width);
        if (text.Length >= width) return text[..width];
        var pad = (width - text.Length) / 2;
        return new string(' ', pad) + text;
    }

    private static string Truncate(string? text, int max)
        => string.IsNullOrEmpty(text) ? string.Empty : text.Length <= max ? text : text[..(max - 1)] + "…";
}