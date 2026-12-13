using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Editor de compras (registro general) con el mismo diseño del editor de proveedores:
/// proveedor, documento y bloques repetibles de producto
/// (nombre, descripción breve, cantidad y total). No modifica el inventario.
/// </summary>
public partial class PurchaseEditorWindow : Window
{
    private readonly IPurchaseService _purchases;
    private readonly ISupplierService _suppliers;

    public ObservableCollection<PurchaseDraftItem> Items { get; } = new();

    public PurchaseEditorWindow(IServiceProvider provider)
    {
        InitializeComponent();

        _purchases = provider.GetRequiredService<IPurchaseService>();
        _suppliers = provider.GetRequiredService<ISupplierService>();

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        SupplierCombo.ItemsSource = await _suppliers.GetSuppliersAsync(null, true);
        SupplierCombo.SelectedIndex = SupplierCombo.Items.Count > 0 ? 0 : -1;

        // Primer producto listo para escribir
        Items.Add(new PurchaseDraftItem { Quantity = 1 });
        UpdateTotal();
    }

    /// <summary>
    /// El total se actualiza cuando cambia cualquier campo de las líneas
    /// (los bloques enlazan directamente con cada PurchaseDraftItem).
    /// </summary>
    private void UpdateTotal()
    {
        var total = Items.Where(i => i is not null).Sum(i => i!.Total);
        TotalText.Text = FormatHelper.Currency(total);
    }

    /// <summary>
    /// El total se recalcula mientras se escribe la cantidad o el total de un producto.
    /// </summary>
    private void OnProductFieldChanged(object sender, TextChangedEventArgs e)
        => UpdateTotal();

    /// <summary>Botón «+ Agregar otro producto».</summary>
    private void OnAddProductClick(object sender, RoutedEventArgs e)
    {
        Items.Add(new PurchaseDraftItem { Quantity = 1 });
        UpdateTotal();
    }

    /// <summary>Botón «Quitar» de un bloque de producto.</summary>
    private void OnRemoveProductClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: PurchaseDraftItem item } && Items.Contains(item))
        {
            // Nunca dejar el formulario sin líneas
            if (Items.Count == 1)
            {
                Items[0] = new PurchaseDraftItem { Quantity = 1 };
            }
            else
            {
                Items.Remove(item);
            }

            UpdateTotal();
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var validas = Items
            .Where(i => i is not null && (!string.IsNullOrWhiteSpace(i.Description) || i.Total > 0 || !string.IsNullOrWhiteSpace(i.Note)))
            .ToList();

        if (validas.Count == 0)
        {
            ShowError("Escribe al menos un producto (nombre, cantidad y total).");
            return;
        }

        foreach (var item in validas)
        {
            if (string.IsNullOrWhiteSpace(item!.Description))
            {
                ShowError("Cada producto necesita su nombre.");
                return;
            }

            if (item.Quantity <= 0)
            {
                ShowError($"La cantidad de '{item.Description}' debe ser mayor a cero.");
                return;
            }

            if (item.Total <= 0)
            {
                ShowError($"El total de '{item.Description}' debe ser mayor a cero.");
                return;
            }
        }

        if (SupplierCombo.SelectedValue is not int supplierId || supplierId <= 0)
        {
            ShowError("Selecciona el proveedor de la compra.");
            return;
        }

        var draft = new PurchaseDraft
        {
            SupplierId = supplierId,
            InvoiceNumber = InvoiceBox.Text.Trim(),
            Items = validas.Select(i => i!).ToList()
        };

        var result = await _purchases.RegisterPurchaseAsync(draft);

        if (!result.Success)
        {
            ShowError(result.Message);
            return;
        }

        MessageBox.Show(
            $"Compra {result.Purchase?.Number} registrada.\n" +
            $"Total: {FormatHelper.Currency(result.Purchase?.Total ?? 0)}",
            "Compra registrada", MessageBoxButton.OK, MessageBoxImage.Information);

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}