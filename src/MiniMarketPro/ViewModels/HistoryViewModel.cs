using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel del historial de ventas: búsqueda, filtros, reimpresión y anulación.
/// </summary>
public partial class HistoryViewModel : ObservableObject, INavigableViewModel
{
    private readonly ISalesService _sales;
    private readonly IPrintService _print;
    private readonly ISettingsService _settings;
    private readonly IExcelService _excel;
    private readonly IPdfService _pdf;
    private readonly IDialogService _dialogs;
    private readonly IUserRepository _users;
    private readonly IAlertService _alerts;

    public HistoryViewModel(
        ISalesService sales,
        IPrintService print,
        ISettingsService settings,
        IExcelService excel,
        IPdfService pdf,
        IDialogService dialogs,
        IUserRepository users,
        IAlertService alerts)
    {
        _sales = sales;
        _print = print;
        _settings = settings;
        _excel = excel;
        _pdf = pdf;
        _dialogs = dialogs;
        _users = users;
        _alerts = alerts;

        ToDate = DateTime.Now;
        FromDate = DateTime.Now.AddMonths(-1);
    }

    // ==================== Filtros ====================
    [ObservableProperty] private DateTime _fromDate;
    [ObservableProperty] private DateTime _toDate;
    [ObservableProperty] private string _searchTerm = string.Empty;
    [ObservableProperty] private User? _selectedUser;
    [ObservableProperty] private PaymentMethod? _selectedPayment;

    /// <summary>Estado seleccionado en el combo: "" = todas, "Completed", "Annulled".</summary>
    [ObservableProperty] private string _selectedStatus = "Todas";

    public ObservableCollection<string> StatusOptions { get; } = new()
    {
        "Todas", "Completadas", "Anuladas"
    };

    /// <summary>Opción del filtro por método de pago (en español).</summary>
    public class PaymentFilterOption
    {
        public string Label { get; set; } = string.Empty;
        public PaymentMethod? Value { get; set; }
    }

    /// <summary>Opciones del filtro de pago; la primera es "(Todos los pagos)".</summary>
    public ObservableCollection<PaymentFilterOption> PaymentOptions { get; } = new()
    {
        new() { Label = "(Todos los pagos)", Value = null },
        new() { Label = "Efectivo", Value = PaymentMethod.Cash },
        new() { Label = "Débito", Value = PaymentMethod.DebitCard },
        new() { Label = "Crédito", Value = PaymentMethod.CreditCard },
        new() { Label = "Transferencia", Value = PaymentMethod.Transfer },
        new() { Label = "QR", Value = PaymentMethod.Qr }
    };

    public ObservableCollection<User> Users { get; } = new();

    // ==================== Resultados ====================
    public ObservableCollection<Sale> Sales { get; } = new();
    [ObservableProperty] private Sale? _selectedSale;
    [ObservableProperty] private int _resultCount;
    [ObservableProperty] private decimal _totalAmount;

    partial void OnSelectedStatusChanged(string value) => SearchCommand.Execute(null);
    partial void OnSelectedUserChanged(User? value) => SearchCommand.Execute(null);

    /// <summary>
    /// Opción de pago seleccionada en el filtro (traduce al enum interno).
    /// </summary>
    [ObservableProperty]
    private PaymentFilterOption? _selectedPaymentOption;

    partial void OnSelectedPaymentOptionChanged(PaymentFilterOption? value)
    {
        SelectedPayment = value?.Value;
        SearchCommand.Execute(null);
    }
    partial void OnFromDateChanged(DateTime value) => SearchCommand.Execute(null);
    partial void OnToDateChanged(DateTime value) => SearchCommand.Execute(null);
    partial void OnSearchTermChanged(string value) => SearchCommand.Execute(null);

    [RelayCommand]
    private async Task LoadedAsync()
    {
        Users.Clear();
        Users.Add(new User { Id = 0, FullName = "(Todos los usuarios)" });

        foreach (var u in await _users.ListOrderedAsync())
            Users.Add(u);

        SelectedUser = Users.FirstOrDefault();

        // Valor por defecto: "(Todos los pagos)" — debe ser la MISMA instancia
        // de la colección para que el ComboBox la muestre seleccionada.
        SelectedPaymentOption = PaymentOptions.FirstOrDefault();

        await SearchAsync();
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    private SaleStatus? MapStatus()
        => SelectedStatus switch
        {
            "Completadas" => SaleStatus.Completed,
            "Anuladas" => SaleStatus.Annulled,
            _ => null
        };

    [RelayCommand]
    private async Task SearchAsync()
    {
        var results = await _sales.GetHistoryAsync(
            FromDate, ToDate,
            SelectedUser?.Id is > 0 ? SelectedUser.Id : null,
            SelectedPayment,
            MapStatus(),
            SearchTerm);

        Sales.Clear();
        foreach (var s in results)
            Sales.Add(s);

        ResultCount = Sales.Count;
        TotalAmount = Sales.Where(s => s.Status == SaleStatus.Completed).Sum(s => s.Total);
    }

    [RelayCommand]
    private async Task ViewDetailAsync()
    {
        if (SelectedSale is null)
        {
            _dialogs.ShowWarning("Selecciona una venta del historial.", "Detalle");
            return;
        }

        var full = await _sales.GetSaleWithItemsAsync(SelectedSale.Id);
        if (full is null)
        {
            _dialogs.ShowError("No se pudo cargar el detalle de la venta.", "Detalle");
            return;
        }

        var window = new Views.SaleDetailWindow(full);
        Helpers.WindowHelper.ShowDialog(window);
    }

    [RelayCommand]
    private async Task ReprintAsync()
    {
        if (SelectedSale is null)
        {
            _dialogs.ShowWarning("Selecciona una venta para reimprimir su ticket.", "Reimprimir");
            return;
        }

        var full = await _sales.GetSaleWithItemsAsync(SelectedSale.Id);
        if (full is null) return;

        if (!_dialogs.Confirm($"¿Reimprimir el ticket de la venta {full.Number}?", "Reimprimir ticket"))
            return;

        var settings = await _settings.GetAsync();
        _print.PrintTicket(full, settings);
    }

    [RelayCommand]
    private async Task AnnulAsync()
    {
        if (SelectedSale is null)
        {
            _dialogs.ShowWarning("Selecciona la venta que deseas anular.", "Anular venta");
            return;
        }

        if (SelectedSale.Status == SaleStatus.Annulled)
        {
            _dialogs.ShowWarning("Esta venta ya está anulada.", "Anular venta");
            return;
        }

        if (!_dialogs.Confirm(
                $"¿Anular la venta {SelectedSale.Number} por {FormatHelper.Currency(SelectedSale.Total)}?\n" +
                "El stock de los productos será devuelto al inventario.", "Anular venta"))
            return;

        var ok = await _sales.AnnulSaleAsync(SelectedSale.Id);
        if (ok)
        {
            _dialogs.ShowInfo("Venta anulada correctamente. Stock actualizado.", "Anular venta");
            await SearchAsync();
        }
        else
        {
            _dialogs.ShowError("No se pudo anular la venta.", "Anular venta");
        }
    }

    [RelayCommand]
    private void ExportExcel()
    {
        var file = _dialogs.SaveFileDialog("Archivo Excel (*.xlsx)|*.xlsx", "HistorialVentas.xlsx", "Exportar ventas");
        if (file is null) return;

        _excel.ExportSales(file, Sales.ToList());
        _dialogs.ShowInfo($"Ventas exportadas a:\n{file}", "Exportar");
    }

    [RelayCommand]
    private void ExportPdf()
    {
        var file = _dialogs.SaveFileDialog("Archivo PDF (*.pdf)|*.pdf", "HistorialVentas.pdf", "Exportar ventas");
        if (file is null) return;

        var rows = Sales.Select(s => new object?[]
        {
            s.Number, FormatHelper.DateTime(s.Date), s.UserName, s.CustomerName,
            s.PaymentMethodName, FormatHelper.Currency(s.Total), s.StatusName
        });

        _pdf.GenerateTableReport(
            file, "Historial de Ventas",
            $" Desde {FromDate:dd-MM-yyyy} hasta {ToDate:dd-MM-yyyy}",
            new[] { "N°", "Fecha", "Usuario", "Cliente", "Pago", "Total", "Estado" },
            rows);

        _dialogs.ShowInfo($"Ventas exportadas a PDF:\n{file}", "Exportar");
    }
}