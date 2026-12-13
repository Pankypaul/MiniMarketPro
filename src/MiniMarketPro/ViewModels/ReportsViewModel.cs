using System.Collections.ObjectModel;
using System.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de reportes: ventas diarias, mensuales, anuales, ganancias y rankings.
/// Los resultados se exponen en un DataTable para poder mostrar columnas dinámicas
/// en el DataGrid (DataGrid no admite columnas generadas desde una colección).
/// </summary>
public partial class ReportsViewModel : ObservableObject, INavigableViewModel
{
    private readonly IReportService _reports;
    private readonly IDialogService _dialogs;
    private readonly IExcelService _excel;
    private readonly IPdfService _pdf;

    public ReportsViewModel(
        IReportService reports,
        IDialogService dialogs,
        IExcelService excel,
        IPdfService pdf)
    {
        _reports = reports;
        _dialogs = dialogs;
        _excel = excel;
        _pdf = pdf;

        ToDate = DateTime.Now;
        FromDate = DateTime.Now.AddMonths(-1);
    }

    // ==================== Filtros ====================
    [ObservableProperty] private DateTime _fromDate;
    [ObservableProperty] private DateTime _toDate;
    [ObservableProperty] private int _year = DateTime.Now.Year;

    public ObservableCollection<string> ReportTypes { get; } = new()
    {
        "Ventas diarias",
        "Ventas mensuales",
        "Ventas anuales",
        "Ganancias",
        "Productos más vendidos",
        "Productos menos vendidos",
        "Ventas por categoría",
        "Ventas por usuario",
        "Ventas por método de pago"
    };

    [ObservableProperty] private string _selectedReportType = "Ventas diarias";

    // ==================== Resultados ====================
    /// <summary>Tabla dinámica de resultados (encabezados + filas).</summary>
    public DataTable ReportTable { get; } = new();

    /// <summary>Nombres de columna actuales (para exportaciones).</summary>
    public ObservableCollection<string> Headers { get; } = new();

    [ObservableProperty] private decimal _totalAmount;
    [ObservableProperty] private decimal _totalProfit;
    [ObservableProperty] private int _resultCount;
    [ObservableProperty] private string _resultSummary = string.Empty;

    partial void OnSelectedReportTypeChanged(string value) => GenerateCommand.Execute(null);

    [RelayCommand]
    private async Task LoadedAsync() => await GenerateAsync();

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task GenerateAsync()
    {
        ResetTable();
        TotalAmount = 0m;
        TotalProfit = 0m;

        switch (SelectedReportType)
        {
            case "Ventas diarias":
                await BuildDailySalesAsync();
                break;

            case "Ventas mensuales":
                await BuildMonthlySalesAsync();
                break;

            case "Ventas anuales":
                await BuildYearlySalesAsync();
                break;

            case "Ganancias":
                await BuildProfitReportAsync();
                break;

            case "Productos más vendidos":
                await BuildTopProductsAsync(top: true);
                break;

            case "Productos menos vendidos":
                await BuildTopProductsAsync(top: false);
                break;

            case "Ventas por categoría":
                await BuildGroupReportAsync(
                    await _reports.GetSalesByCategoryAsync(FromDate, ToDate),
                    "Categoría");
                break;

            case "Ventas por usuario":
                await BuildGroupReportAsync(
                    await _reports.GetSalesByUserAsync(FromDate, ToDate),
                    "Usuario");
                break;

            case "Ventas por método de pago":
                await BuildGroupReportAsync(
                    await _reports.GetSalesByPaymentMethodAsync(FromDate, ToDate),
                    "Método de pago");
                break;
        }

        ResultCount = ReportTable.Rows.Count;
        ResultSummary = $"{ReportTable.Rows.Count} registros encontrados";
    }

    private async Task BuildDailySalesAsync()
    {
        DefineColumns("Fecha", "Ventas", "Total", "Ganancia");

        var data = await _reports.GetDailySalesAsync(FromDate, ToDate);
        foreach (var item in data)
        {
            AddRow(item.Period, item.SalesCount.ToString(),
                FormatHelper.Currency(item.Total), FormatHelper.Currency(item.Profit));

            TotalAmount += item.Total;
            TotalProfit += item.Profit;
        }
    }

    private async Task BuildMonthlySalesAsync()
    {
        DefineColumns("Mes", "Ventas", "Total", "Ganancia");

        var data = await _reports.GetMonthlySalesAsync(Year);
        foreach (var item in data)
        {
            AddRow(item.Period, item.SalesCount.ToString(),
                FormatHelper.Currency(item.Total), FormatHelper.Currency(item.Profit));

            TotalAmount += item.Total;
            TotalProfit += item.Profit;
        }
    }

    private async Task BuildYearlySalesAsync()
    {
        DefineColumns("Año", "Ventas", "Total", "Ganancia");

        var data = await _reports.GetYearlySalesAsync();
        foreach (var item in data)
        {
            AddRow(item.Period, item.SalesCount.ToString(),
                FormatHelper.Currency(item.Total), FormatHelper.Currency(item.Profit));

            TotalAmount += item.Total;
            TotalProfit += item.Profit;
        }
    }

    private async Task BuildProfitReportAsync()
    {
        DefineColumns("Período", "Ventas", "Total", "Ganancia");

        var daily = await _reports.GetDailySalesAsync(FromDate, ToDate);
        foreach (var item in daily)
        {
            AddRow(item.Period, item.SalesCount.ToString(),
                FormatHelper.Currency(item.Total), FormatHelper.Currency(item.Profit));

            TotalAmount += item.Total;
            TotalProfit += item.Profit;
        }
    }

    private async Task BuildTopProductsAsync(bool top)
    {
        DefineColumns("Producto", "Unidades vendidas", "Total vendido");

        var data = top
            ? await _reports.GetTopProductsAsync(20, FromDate, ToDate)
            : await _reports.GetLeastSoldProductsAsync(20, FromDate, ToDate);

        foreach (var item in data)
        {
            AddRow(item.Name, item.QuantitySold.ToString(), FormatHelper.Currency(item.TotalSold));
            TotalAmount += item.TotalSold;
        }
    }

    private Task BuildGroupReportAsync(IReadOnlyList<GroupTotal> data, string firstHeader)
    {
        DefineColumns(firstHeader, "Operaciones", "Total");

        foreach (var item in data)
        {
            AddRow(item.Label, item.Count.ToString(), FormatHelper.Currency(item.Total));
            TotalAmount += item.Total;
        }

        return Task.CompletedTask;
    }

    private void ResetTable()
    {
        ReportTable.Clear();
        ReportTable.Columns.Clear();
        Headers.Clear();
    }

    /// <summary>Define las columnas de la tabla (una sola vez por reporte).</summary>
    private void DefineColumns(params string[] headers)
    {
        if (ReportTable.Columns.Count > 0) return;

        foreach (var header in headers)
        {
            ReportTable.Columns.Add(header, typeof(string));
            Headers.Add(header);
        }
    }

    private void AddRow(params object?[] values)
    {
        var row = ReportTable.NewRow();
        for (var i = 0; i < values.Length && i < ReportTable.Columns.Count; i++)
            row[i] = values[i]?.ToString() ?? string.Empty;

        ReportTable.Rows.Add(row);
    }

    // ==================== Exportaciones ====================

    [RelayCommand]
    private void ExportExcel()
    {
        var file = _dialogs.SaveFileDialog(
            "Archivo Excel (*.xlsx)|*.xlsx", $"Reporte_{SelectedReportType.Replace(" ", "")}.xlsx", "Exportar reporte");

        if (file is null) return;

        var rows = ReportTable.AsEnumerable()
            .Select(r => (IReadOnlyList<object?>)ReportTable.Columns
                .Cast<DataColumn>()
                .Select(c => r[c])
                .ToList());

        _excel.ExportGenericReport(file, "Reporte", Headers.ToList(), rows);

        _dialogs.ShowInfo($"Reporte exportado a:\n{file}", "Exportar");
    }

    [RelayCommand]
    private void ExportPdf()
    {
        var file = _dialogs.SaveFileDialog(
            "Archivo PDF (*.pdf)|*.pdf", $"Reporte_{SelectedReportType.Replace(" ", "")}.pdf", "Exportar reporte");

        if (file is null) return;

        var rows = ReportTable.AsEnumerable()
            .Select(r => (IReadOnlyList<object?>)ReportTable.Columns
                .Cast<DataColumn>()
                .Select(c => r[c])
                .ToList());

        _pdf.GenerateTableReport(
            file, $"Reporte: {SelectedReportType}",
            $"Desde {FromDate:dd-MM-yyyy} hasta {ToDate:dd-MM-yyyy} · " +
            $"Total: {FormatHelper.Currency(TotalAmount)}",
            Headers.ToList(),
            rows);

        _dialogs.ShowInfo($"Reporte exportado a PDF:\n{file}", "Exportar");
    }
}