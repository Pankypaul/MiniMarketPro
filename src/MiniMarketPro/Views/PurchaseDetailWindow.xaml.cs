using System.Windows;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;

namespace MiniMarketPro.Views;

/// <summary>
/// Ventana de detalle de una compra: datos del proveedor y tabla de productos.
/// </summary>
public partial class PurchaseDetailWindow : Window
{
    private readonly Purchase _purchase;

    public PurchaseDetailWindow(Purchase purchase)
    {
        InitializeComponent();

        _purchase = purchase;

        Title = $"Compra {purchase.Number}";
        NumberText.Text = purchase.Number;
        DateText.Text = FormatHelper.DateTime(purchase.Date);
        InvoiceText.Text = string.IsNullOrWhiteSpace(purchase.InvoiceNumber)
            ? "—"
            : purchase.InvoiceNumber;
        SupplierText.Text = purchase.Supplier?.Name ?? "—";
        UserText.Text = purchase.User?.FullName ?? "—";

        var unidades = purchase.Items.Sum(i => i.Quantity);
        var lineas = purchase.Items.Count;

        TotalText.Text = FormatHelper.Currency(purchase.Total);
        SummaryText.Text = $"{lineas} producto(s) · {unidades} unidades";

        ItemsGrid.ItemsSource = purchase.Items;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}