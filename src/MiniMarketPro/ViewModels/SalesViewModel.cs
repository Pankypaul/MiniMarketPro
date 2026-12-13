using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// Opción de método de pago para el combo del punto de venta.
/// </summary>
public class PaymentOption
{
    public string Label { get; set; } = string.Empty;
    public PaymentMethod Value { get; set; }
}

/// <summary>
/// ViewModel del punto de venta (caja registradora): carrito, pagos y cobro.
/// </summary>
public partial class SalesViewModel : ObservableObject, INavigableViewModel
{
    private readonly ISalesService _sales;
    private readonly IProductService _products;
    private readonly ICashRegisterService _cash;
    private readonly ICustomerService _customers;
    private readonly IPrintService _print;
    private readonly ISettingsService _settings;
    private readonly IDialogService _dialogs;
    private readonly ILogService _log;

    public SalesViewModel(
        ISalesService sales,
        IProductService products,
        ICashRegisterService cash,
        ICustomerService customers,
        IPrintService print,
        ISettingsService settings,
        IDialogService dialogs,
        ILogService log)
    {
        _sales = sales;
        _products = products;
        _cash = cash;
        _customers = customers;
        _print = print;
        _settings = settings;
        _dialogs = dialogs;
        _log = log;

        PaymentOptions = new ObservableCollection<PaymentOption>
        {
            new() { Label = "Efectivo", Value = PaymentMethod.Cash },
            new() { Label = "Débito", Value = PaymentMethod.DebitCard },
            new() { Label = "Crédito", Value = PaymentMethod.CreditCard },
            new() { Label = "Transferencia", Value = PaymentMethod.Transfer },
            new() { Label = "QR", Value = PaymentMethod.Qr }
        };
    }

    // ==================== Búsqueda de productos ====================
    [ObservableProperty] private string _searchTerm = string.Empty;
    [ObservableProperty] private string _barcodeInput = string.Empty;
    public ObservableCollection<Product> SearchResults { get; } = new();
    [ObservableProperty] private Product? _selectedSearchResult;

    // ==================== Carrito ====================
    public ObservableCollection<CartItem> Cart { get; } = new();
    [ObservableProperty] private CartItem? _selectedCartItem;

    [ObservableProperty] private int _itemCount;
    [ObservableProperty] private decimal _subtotal;
    [ObservableProperty] private decimal _globalDiscount;
    [ObservableProperty] private decimal _total;
    [ObservableProperty] private decimal _estimatedProfit;

    // ==================== Pago ====================
    public ObservableCollection<PaymentOption> PaymentOptions { get; }

    /// <summary>
    /// Método de pago seleccionado. Arranca en null para OBLIGAR a elegirlo
    /// antes de confirmar la venta.
    /// </summary>
    [ObservableProperty] private PaymentOption? _selectedPayment;

    /// <summary>Indica si se puede confirmar la venta (hay ítems, método de pago y caja abierta).</summary>
    [ObservableProperty] private bool _canConfirmSale;

    [ObservableProperty] private string _amountPaidText = "0";
    [ObservableProperty] private decimal _change;
    [ObservableProperty] private string _changeText = "$ 0";

    /// <summary>Indica si el método de pago seleccionado es efectivo (muestra monto recibido/vuelto).</summary>
    [ObservableProperty] private bool _isCashPayment;

    // ==================== Cliente (opcional) ====================
    public ObservableCollection<Customer> Customers { get; } = new();
    [ObservableProperty] private Customer? _selectedCustomer;

    // ==================== Estado de caja ====================
    [ObservableProperty] private bool _isCashOpen;
    [ObservableProperty] private string _cashStatusMessage = "Verificando caja…";

    // ==================== Última venta ====================
    [ObservableProperty] private string _lastSaleNumber = string.Empty;

    [ObservableProperty] private int _lastSaleId;

    partial void OnSelectedPaymentChanged(PaymentOption? value)
    {
        IsCashPayment = value?.Value == PaymentMethod.Cash;

        // Al cambiar a efectivo el monto recibido arranca en 0 (no viene con el total).
        if (value?.Value == PaymentMethod.Cash)
            AmountPaidText = "0";

        Recalculate();
    }

    /// <summary>Actualiza si el botón de confirmar venta está disponible.</summary>
    private void UpdateCanConfirm()
        => CanConfirmSale = Cart.Count > 0 && SelectedPayment is not null && IsCashOpen;

    /// <summary>
    /// Búsqueda en vivo: filtra los productos mientras el usuario escribe.
    /// </summary>
    partial void OnSearchTermChanged(string value) => SearchProductsCommand.Execute(null);

    /// <summary>
    /// Al escribir el monto recibido se recalcula el vuelto al instante.
    /// </summary>
    partial void OnAmountPaidTextChanged(string value) => Recalculate();

    [RelayCommand]
    private async Task LoadedAsync()
    {
        await LoadCustomersAsync();
        await CheckCashStatusAsync();
        await SearchProductsAsync();
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task LoadCustomersAsync()
    {
        Customers.Clear();
        Customers.Add(new Customer { Id = 0, Name = "(Cliente general)" });

        var customers = await _customers.GetCustomersAsync(null, true);
        foreach (var c in customers)
            Customers.Add(c);

        SelectedCustomer = Customers.FirstOrDefault();
    }

    [RelayCommand]
    private async Task CheckCashStatusAsync()
    {
        var register = await _cash.GetCurrentAsync();
        IsCashOpen = register is not null;
        CashStatusMessage = register is null
            ? "⚠ Caja cerrada — abre caja antes de vender"
            : $"✔ Caja abierta desde las {register.OpenedAt:HH:mm}";

        UpdateCanConfirm();
    }

    [RelayCommand]
    private async Task SearchProductsAsync()
    {
        SearchResults.Clear();

        var results = await _products.GetInventoryAsync(SearchTerm, null, true);
        foreach (var p in results.Take(50))
            SearchResults.Add(p);
    }

    /// <summary>
    /// Agrega un producto al carrito usando el código de barras (escáner).
    /// Acepta el código como parámetro (captura global desde la vista) o, si no se
    /// indica, el escrito en el cuadro de código de barras.
    /// </summary>
    [RelayCommand]
    private async Task ScanBarcodeAsync(string? code = null)
    {
        code = code?.Trim();
        if (string.IsNullOrWhiteSpace(code)) code = BarcodeInput?.Trim();
        if (string.IsNullOrWhiteSpace(code)) return;

        var found = (await _products.GetInventoryAsync(code, null, true))
            .FirstOrDefault(p => p.Barcode == code || p.Code == code);

        if (found is null)
        {
            _dialogs.ShowWarning($"No se encontró ningún producto con el código '{code}'.", "Escanear");
            return;
        }

        AddProduct(found);
        BarcodeInput = string.Empty;
    }

    [RelayCommand]
    private void AddSelectedProduct()
    {
        if (SelectedSearchResult is null) return;
        AddProduct(SelectedSearchResult);
    }

    /// <summary>Agrega un producto al carrito (o incrementa su cantidad si ya existe).</summary>
    private void AddProduct(Product product)
    {
        if (product.Stock <= 0)
        {
            _dialogs.ShowWarning($"El producto '{product.Name}' no tiene stock disponible.", "Sin stock");
            return;
        }

        var existing = Cart.FirstOrDefault(i => i.ProductId == product.Id);
        if (existing is not null)
        {
            if (existing.Quantity >= product.Stock)
            {
                _dialogs.ShowWarning(
                    $"Stock máximo alcanzado para '{product.Name}' ({product.Stock} unidades).", "Stock insuficiente");
                return;
            }

            existing.Quantity++;
        }
        else
        {
            Cart.Add(new CartItem
            {
                ProductId = product.Id,
                Code = product.Code,
                Barcode = product.Barcode ?? string.Empty,
                Description = product.Name,
                Quantity = 1,
                UnitPrice = product.SalePrice,
                UnitCost = product.PurchasePrice,
                AvailableStock = product.Stock,
                TaxRate = product.TaxRate
            });
        }

        Recalculate();
    }

    [RelayCommand]
    private void IncreaseQuantity(CartItem? item)
    {
        var target = item ?? SelectedCartItem;
        if (target is null) return;

        if (target.Quantity >= target.AvailableStock)
        {
            _dialogs.ShowWarning("No hay más stock disponible para este producto.", "Stock insuficiente");
            return;
        }

        target.Quantity++;
        Recalculate();
    }

    [RelayCommand]
    private void DecreaseQuantity(CartItem? item)
    {
        var target = item ?? SelectedCartItem;
        if (target is null) return;

        if (target.Quantity <= 1)
        {
            Cart.Remove(target);
            if (ReferenceEquals(SelectedCartItem, target)) SelectedCartItem = null;
        }
        else
        {
            target.Quantity--;
        }

        Recalculate();
    }

    [RelayCommand]
    private void RemoveFromCart(CartItem? item)
    {
        var target = item ?? SelectedCartItem;
        if (target is null) return;

        Cart.Remove(target);
        if (ReferenceEquals(SelectedCartItem, target)) SelectedCartItem = null;

        Recalculate();
    }

    [RelayCommand]
    private void EditQuantity(CartItem? item)
    {
        var target = item ?? SelectedCartItem;
        if (target is null) return;

        var dialog = new Views.InputDialog("Editar cantidad", $"Cantidad de '{target.Description}':",
            target.Quantity.ToString(), numeric: true, maxDecimals: 0);

        if (Helpers.WindowHelper.ShowDialog(dialog) == true &&
            Helpers.FormatHelper.TryParseInt(dialog.Value, out var qty) &&
            qty > 0 && qty <= target.AvailableStock)
        {
            target.Quantity = qty;
            Recalculate();
        }
    }

    [RelayCommand]
    private void EditLineDiscount(CartItem? item)
    {
        var target = item ?? SelectedCartItem;
        if (target is null) return;

        var dialog = new Views.InputDialog("Descuento de línea",
            $"Descuento para '{target.Description}' ($):",
            target.LineDiscount.ToString("0"), numeric: true);

        if (Helpers.WindowHelper.ShowDialog(dialog) == true &&
            Helpers.FormatHelper.TryParseDecimal(dialog.Value, out var discount) &&
            discount >= 0 && discount < target.UnitPrice * target.Quantity)
        {
            target.LineDiscount = discount;
            Recalculate();
        }
    }

    [RelayCommand]
    private void ApplyGlobalDiscount()
    {
        var dialog = new Views.InputDialog("Descuento global",
            "Descuento aplicado al total de la venta ($):",
            GlobalDiscount.ToString("0"), numeric: true);

        if (Helpers.WindowHelper.ShowDialog(dialog) == true &&
            Helpers.FormatHelper.TryParseDecimal(dialog.Value, out var discount) && discount >= 0)
        {
            GlobalDiscount = discount;
            Recalculate();
        }
    }

    [RelayCommand]
    private void ClearCart()
    {
        if (Cart.Count == 0) return;
        if (!_dialogs.Confirm("¿Vaciar el carrito de compras?", "Nueva venta")) return;

        Cart.Clear();
        GlobalDiscount = 0m;
        Recalculate();
    }

    [RelayCommand]
    private void NewSale()
    {
        Cart.Clear();
        GlobalDiscount = 0m;
        SearchTerm = string.Empty;
        SelectedCustomer = Customers.FirstOrDefault();

        // Se obliga a elegir método de pago y monto en cada venta nueva.
        SelectedPayment = null;
        AmountPaidText = "0";
        BarcodeInput = string.Empty;

        Recalculate();
        _ = SearchProductsAsync();
    }

    /// <summary>
    /// Recalcula los totales (usado por la vista al editar la cantidad en la tabla).
    /// </summary>
    public void RecalculateTotals() => Recalculate();

    /// <summary>Recalcula subtotal, total, vuelto y ganancia estimada.</summary>
    private void Recalculate()
    {
        Subtotal = Cart.Sum(i => i.UnitPrice * i.Quantity);
        var itemsDiscount = Cart.Sum(i => i.LineDiscount);
        Total = Math.Max(0m, Subtotal - itemsDiscount - GlobalDiscount);
        ItemCount = Cart.Sum(i => i.Quantity);
        EstimatedProfit = Cart.Sum(i => i.LineProfit) - GlobalDiscount;

        if (SelectedPayment?.Value == PaymentMethod.Cash)
        {
            IsCashPayment = true;
            if (Helpers.FormatHelper.TryParseDecimal(AmountPaidText, out var paid))
                // Sin venta en curso no hay vuelto que mostrar.
                Change = Total > 0m ? Math.Max(0m, paid - Total) : 0m;
        }
        else
        {
            // Con tarjeta/transferencia no se pide monto recibido: el campo no se muestra.
            IsCashPayment = false;
            Change = 0m;
        }

        ChangeText = FormatHelper.Currency(Change);
        UpdateCanConfirm();
    }

    /// <summary>Confirma la venta: valida caja, registra, descuenta stock y pregunta por impresión.</summary>
    [RelayCommand]
    private async Task ConfirmSaleAsync()
    {
        if (Cart.Count == 0)
        {
            _dialogs.ShowWarning("Agrega productos al carrito antes de cobrar.", "Venta vacía");
            return;
        }

        if (!IsCashOpen)
        {
            _dialogs.ShowError("Debes abrir la caja antes de registrar ventas.", "Caja cerrada");
            return;
        }

        if (SelectedPayment is null)
        {
            _dialogs.ShowWarning("Selecciona un método de pago.", "Método de pago");
            return;
        }

        var amountPaid = 0m;
        if (SelectedPayment.Value == PaymentMethod.Cash)
        {
            if (!Helpers.FormatHelper.TryParseDecimal(AmountPaidText, out amountPaid) || amountPaid < Total)
            {
                _dialogs.ShowError("El monto recibido es insuficiente para cubrir el total.", "Monto insuficiente");
                return;
            }
        }

        var draft = new SaleDraft
        {
            Items = Cart.ToList(),
            PaymentMethod = SelectedPayment.Value,
            AmountPaid = amountPaid,
            Discount = GlobalDiscount,
            CustomerId = SelectedCustomer?.Id is > 0 ? SelectedCustomer.Id : null,
            Notes = string.Empty
        };

        var result = await _sales.CreateSaleAsync(draft);

        if (!result.Success)
        {
            _dialogs.ShowError(result.Message, "No se pudo registrar la venta");
            return;
        }

        LastSaleNumber = result.Sale?.Number ?? string.Empty;
        LastSaleId = result.Sale?.Id ?? 0;

        // Preguntar si se imprime el ticket
        if (result.Sale is not null && _dialogs.Confirm(
                $"Venta {result.Sale.Number} registrada por {FormatHelper.Currency(result.Sale.Total)}.\n\n¿Imprimir ticket?",
                "Venta completada"))
        {
            var settings = await _settings.GetAsync();
            var fullSale = await _sales.GetSaleWithItemsAsync(result.Sale.Id);
            if (fullSale is not null)
                _print.PrintTicket(fullSale, settings);
        }

        NewSaleCommand.Execute(null);
    }

    [RelayCommand]
    private async Task ReprintLastTicketAsync()
    {
        if (LastSaleId <= 0)
        {
            _dialogs.ShowWarning("Aún no se ha registrado ninguna venta en esta sesión.", "Reimprimir");
            return;
        }

        var sale = await _sales.GetSaleWithItemsAsync(LastSaleId);
        if (sale is null)
        {
            _dialogs.ShowError("No se encontró la última venta.", "Reimprimir");
            return;
        }

        var settings = await _settings.GetAsync();
        _print.PrintTicketPreview(sale, settings);
    }
}