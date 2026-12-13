using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel del panel principal (dashboard con estadísticas del día).
/// </summary>
public partial class DashboardViewModel : ObservableObject, INavigableViewModel
{
    private readonly IReportService _reports;
    private readonly IAlertService _alerts;

    public DashboardViewModel(IReportService reports, IAlertService alerts)
    {
        _reports = reports;
        _alerts = alerts;
    }

    // ==================== Tarjetas de estadísticas ====================
    [ObservableProperty] private int _totalProducts;
    [ObservableProperty] private int _lowStockCount;
    [ObservableProperty] private int _outOfStockCount;
    [ObservableProperty] private int _salesTodayCount;
    [ObservableProperty] private decimal _salesTodayTotal;
    [ObservableProperty] private decimal _profitToday;
    [ObservableProperty] private decimal _cashToday;
    [ObservableProperty] private decimal _cardToday;
    [ObservableProperty] private int _activeCustomers;

    // ==================== Gráfico semanal ====================
    public ObservableCollection<ChartPoint> WeeklyChart { get; } = new();

    [ObservableProperty] private decimal _maxChartValue;

    // ==================== Top productos ====================
    public ObservableCollection<ProductRanking> TopProducts { get; } = new();

    // ==================== Últimas ventas ====================
    public ObservableCollection<Sale> RecentSales { get; } = new();

    // ==================== Alertas ====================
    public ObservableCollection<StockAlert> Alerts { get; } = new();

    [ObservableProperty] private bool _hasAlerts;

    [RelayCommand]
    private async Task LoadedAsync()
    {
        var stats = await _reports.GetDashboardStatsAsync();

        TotalProducts = stats.TotalProducts;
        LowStockCount = stats.LowStockCount;
        OutOfStockCount = stats.OutOfStockCount;
        SalesTodayCount = stats.SalesTodayCount;
        SalesTodayTotal = stats.SalesTodayTotal;
        ProfitToday = stats.ProfitToday;
        CashToday = stats.CashToday;
        CardToday = stats.CardToday;
        ActiveCustomers = stats.ActiveCustomers;

        // Gráfico
        WeeklyChart.Clear();
        var week = await _reports.GetWeeklyChartAsync();
        MaxChartValue = week.Any() ? week.Max(p => p.Value) : 0m;

        foreach (var point in week)
        {
            point.BarHeight = MaxChartValue <= 0
                ? 2
                : Math.Max(3, (double)(point.Value / MaxChartValue) * 150);

            WeeklyChart.Add(point);
        }

        // Top productos del mes
        TopProducts.Clear();
        var top = await _reports.GetTopProductsAsync(5, DateTime.Today.AddMonths(-1), DateTime.Now);
        foreach (var p in top) TopProducts.Add(p);

        // Últimas ventas
        RecentSales.Clear();
        var recent = await _reports.GetRecentSalesAsync(10);
        foreach (var s in recent) RecentSales.Add(s);

        // Alertas de stock
        Alerts.Clear();
        var alerts = await _alerts.GetAlertsAsync();
        foreach (var a in alerts) Alerts.Add(a);
        HasAlerts = Alerts.Count > 0;
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);
}