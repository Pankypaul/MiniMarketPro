using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Ventana de detalle de una venta: muestra los ítems y permite reimprimir el ticket.
/// </summary>
public partial class SaleDetailWindow : Window
{
    private readonly ISettingsService _settings;
    private readonly IPrintService _print;
    private readonly Sale _sale;

    public SaleDetailWindow(Sale sale)
    {
        InitializeComponent();

        _sale = sale;

        _settings = App.ServiceProvider!.GetRequiredService<ISettingsService>();
        _print = App.ServiceProvider!.GetRequiredService<IPrintService>();

        Title = $"Venta {sale.Number}";
        NumberText.Text = sale.Number;
        DateText.Text = FormatHelper.DateTime(sale.Date);
        UserText.Text = sale.User?.FullName ?? "—";
        CustomerText.Text = sale.Customer?.Name ?? "Cliente general";
        PaymentText.Text = sale.PaymentMethodName;
        StatusText.Text = sale.StatusName;
        TotalText.Text = FormatHelper.Currency(sale.Total);

        ItemsGrid.ItemsSource = sale.Items.ToList();
    }

    private async void OnPrintClick(object sender, RoutedEventArgs e)
    {
        var settings = await _settings.GetAsync();

        if (MessageBox.Show($"¿Reimprimir el ticket de la venta {_sale.Number}?", "Reimprimir ticket",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            _print.PrintTicket(_sale, settings);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}