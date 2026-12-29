using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

// ==================== DTOs de reportes ====================

/// <summary>Estadísticas principales del dashboard.</summary>
public class DashboardStats
{
    public int TotalProducts { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int SalesTodayCount { get; set; }
    public decimal SalesTodayTotal { get; set; }
    public decimal ProfitToday { get; set; }
    public decimal CashToday { get; set; }
    public decimal CardToday { get; set; }
    public int ActiveCustomers { get; set; }
}

/// <summary>Punto del gráfico de ventas por día.</summary>
public class ChartPoint
{
    public string Label { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
    public int Count { get; set; }

    /// <summary>Altura normalizada de la barra (0 a 150 px), calculada por el ViewModel.</summary>
    public double BarHeight { get; set; }

    /// <summary>Indica si el punto corresponde al día de hoy (se resalta en el gráfico).</summary>
    public bool IsToday { get; set; }
}

/// <summary>Producto más o menos vendido.</summary>
public class ProductRanking
{
    public string Name { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal TotalSold { get; set; }
}

/// <summary>Resumen de ventas por período.</summary>
public class PeriodSummary
{
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int SalesCount { get; set; }
    public decimal Total { get; set; }
    public decimal Profit { get; set; }
}

/// <summary>Agrupación genérica etiqueta/valor para reportes.</summary>
public class GroupTotal
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Total { get; set; }
}

/// <summary>
/// Servicio de reportes y estadísticas del dashboard.
/// </summary>
public interface IReportService
{
    Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ChartPoint>> GetWeeklyChartAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetRecentSalesAsync(int count = 10, CancellationToken ct = default);
    Task<IReadOnlyList<ProductRanking>> GetTopProductsAsync(int top, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<IReadOnlyList<ProductRanking>> GetLeastSoldProductsAsync(int top, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<IReadOnlyList<PeriodSummary>> GetDailySalesAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<IReadOnlyList<PeriodSummary>> GetMonthlySalesAsync(int year, CancellationToken ct = default);
    Task<IReadOnlyList<PeriodSummary>> GetYearlySalesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<GroupTotal>> GetSalesByCategoryAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<IReadOnlyList<GroupTotal>> GetSalesByUserAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<IReadOnlyList<GroupTotal>> GetSalesByPaymentMethodAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<(decimal Total, decimal Profit)> GetTotalsAsync(DateTime from, DateTime to, CancellationToken ct = default);
}

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db) => _db = db;

    /// <summary>Estadísticas del día para el dashboard.</summary>
    public async Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var salesToday = await _db.Sales
            .AsNoTracking()
            .Where(s => s.Date >= today && s.Date < tomorrow && s.Status == SaleStatus.Completed)
            .ToListAsync(ct);

        return new DashboardStats
        {
            TotalProducts = await _db.Products.CountAsync(p => p.IsActive, ct),
            LowStockCount = await _db.Products.CountAsync(p => p.IsActive && p.Stock > 0 && p.Stock <= p.MinStock, ct),
            OutOfStockCount = await _db.Products.CountAsync(p => p.IsActive && p.Stock <= 0, ct),
            SalesTodayCount = salesToday.Count,
            SalesTodayTotal = salesToday.Sum(s => s.Total),
            ProfitToday = salesToday.Sum(s => s.Profit),
            CashToday = salesToday.Where(s => s.PaymentMethod == PaymentMethod.Cash).Sum(s => s.Total),
            CardToday = salesToday.Where(s => s.PaymentMethod is PaymentMethod.DebitCard or PaymentMethod.CreditCard or PaymentMethod.Card)
                .Sum(s => s.Total),
            ActiveCustomers = await _db.Customers.CountAsync(c => c.IsActive, ct)
        };
    }

    /// <summary>Ventas de los últimos 7 días para el gráfico semanal.</summary>
    /// <summary>Últimas ventas registradas (para el dashboard).</summary>
    public async Task<IReadOnlyList<Sale>> GetRecentSalesAsync(int count = 10, CancellationToken ct = default)
        => await _db.Sales.AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Customer)
            .OrderByDescending(s => s.Date)
            .Take(count)
            .ToListAsync(ct);

    /// <summary>
    /// Ventas de los últimos 7 días para el gráfico semanal.
    /// NOTA: las agregaciones se realizan en memoria porque el proveedor SQLite
    /// de EF Core 8 no traduce SUM de decimales a SQL.
    /// </summary>
    public async Task<IReadOnlyList<ChartPoint>> GetWeeklyChartAsync(CancellationToken ct = default)
    {
        var from = DateTime.Today.AddDays(-6);
        var to = DateTime.Today.AddDays(1).AddTicks(-1);

        var ventas = await _db.Sales
            .AsNoTracking()
            .Where(s => s.Date >= from && s.Date <= to && s.Status == SaleStatus.Completed)
            .Select(s => new { s.Date, s.Total })
            .ToListAsync(ct);

        var porDia = ventas
            .GroupBy(v => v.Date.Date)
            .ToDictionary(g => g.Key, g => (Total: g.Sum(v => v.Total), Count: g.Count()));

        var days = new[] { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };

        return Enumerable.Range(0, 7)
            .Select(i =>
            {
                var day = from.AddDays(i);
                porDia.TryGetValue(day, out var agg);

                return new ChartPoint
                {
                    Date = day,
                    Label = days[(int)day.DayOfWeek == 0 ? 6 : (int)day.DayOfWeek - 1],
                    Value = agg.Total,
                    Count = agg.Count,
                    IsToday = day == DateTime.Today
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyList<ProductRanking>> GetTopProductsAsync(
        int top, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var items = await FetchSaleItemsAsync(from, to, ct);

        return items
            .GroupBy(i => i.Description)
            .Select(g => new ProductRanking
            {
                Name = g.Key,
                QuantitySold = g.Sum(i => i.Quantity),
                TotalSold = g.Sum(i => i.LineTotal)
            })
            .OrderByDescending(r => r.QuantitySold)
            .Take(top)
            .ToList();
    }

    public async Task<IReadOnlyList<ProductRanking>> GetLeastSoldProductsAsync(
        int top, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var items = await FetchSaleItemsAsync(from, to, ct);

        return items
            .GroupBy(i => i.Description)
            .Select(g => new ProductRanking
            {
                Name = g.Key,
                QuantitySold = g.Sum(i => i.Quantity),
                TotalSold = g.Sum(i => i.LineTotal)
            })
            .OrderBy(r => r.QuantitySold)
            .Take(top)
            .ToList();
    }

    public async Task<IReadOnlyList<PeriodSummary>> GetDailySalesAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var ventas = await _db.Sales
            .AsNoTracking()
            .Where(s => s.Date >= from.Date && s.Date <= to.Date.AddDays(1).AddTicks(-1)
                        && s.Status == SaleStatus.Completed)
            .Select(s => new { s.Date, s.Total, s.Profit })
            .ToListAsync(ct);

        return ventas
            .GroupBy(s => s.Date.Date)
            .Select(g => new PeriodSummary
            {
                Date = g.Key,
                Period = g.Key.ToString("dd-MM-yyyy"),
                SalesCount = g.Count(),
                Total = g.Sum(s => s.Total),
                Profit = g.Sum(s => s.Profit)
            })
            .OrderBy(r => r.Date)
            .ToList();
    }

    public async Task<IReadOnlyList<PeriodSummary>> GetMonthlySalesAsync(int year, CancellationToken ct = default)
    {
        var from = new DateTime(year, 1, 1);
        var to = new DateTime(year, 12, 31);

        var ventas = await _db.Sales
            .AsNoTracking()
            .Where(s => s.Date >= from && s.Date <= to.AddDays(1).AddTicks(-1)
                        && s.Status == SaleStatus.Completed)
            .Select(s => new { s.Date, s.Total, s.Profit })
            .ToListAsync(ct);

        return ventas
            .GroupBy(s => new { s.Date.Year, s.Date.Month })
            .Select(g => new PeriodSummary
            {
                Date = new DateTime(g.Key.Year, g.Key.Month, 1),
                Period = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                SalesCount = g.Count(),
                Total = g.Sum(s => s.Total),
                Profit = g.Sum(s => s.Profit)
            })
            .OrderBy(r => r.Date)
            .ToList();
    }

    public async Task<IReadOnlyList<PeriodSummary>> GetYearlySalesAsync(CancellationToken ct = default)
    {
        var ventas = await _db.Sales
            .AsNoTracking()
            .Where(s => s.Status == SaleStatus.Completed)
            .Select(s => new { s.Date, s.Total, s.Profit })
            .ToListAsync(ct);

        return ventas
            .GroupBy(s => s.Date.Year)
            .Select(g => new PeriodSummary
            {
                Date = new DateTime(g.Key, 1, 1),
                Period = g.Key.ToString(),
                SalesCount = g.Count(),
                Total = g.Sum(s => s.Total),
                Profit = g.Sum(s => s.Profit)
            })
            .OrderBy(r => r.Date)
            .ToList();
    }

    public async Task<IReadOnlyList<GroupTotal>> GetSalesByCategoryAsync(
        DateTime fromDate, DateTime toDate, CancellationToken ct = default)
    {
        // Usa las propiedades de navegación (EF arma los LEFT JOIN automáticamente).
        var filas = await (from s in _db.Sales.AsNoTracking()
                           from i in s.Items
                           where s.Date >= fromDate.Date && s.Date <= toDate.Date.AddDays(1).AddTicks(-1)
                                 && s.Status == SaleStatus.Completed
                           select new
                           {
                               Category = i.Product != null && i.Product.Category != null
                                   ? i.Product.Category.Name
                                   : "Sin categoría",
                               i.LineTotal
                           })
                          .ToListAsync(ct);

        return filas
            .GroupBy(f => f.Category)
            .Select(g => new GroupTotal
            {
                Label = g.Key,
                Count = g.Count(),
                Total = g.Sum(f => f.LineTotal)
            })
            .OrderByDescending(g => g.Total)
            .ToList();
    }

    public async Task<IReadOnlyList<GroupTotal>> GetSalesByUserAsync(
        DateTime fromDate, DateTime toDate, CancellationToken ct = default)
    {
        var filas = await (from s in _db.Sales.AsNoTracking()
                           where s.Date >= fromDate.Date && s.Date <= toDate.Date.AddDays(1).AddTicks(-1)
                                 && s.Status == SaleStatus.Completed
                           select new
                           {
                               User = s.User != null ? s.User.FullName : "—",
                               s.Total
                           })
                          .ToListAsync(ct);

        return filas
            .GroupBy(f => f.User)
            .Select(g => new GroupTotal
            {
                Label = g.Key,
                Count = g.Count(),
                Total = g.Sum(f => f.Total)
            })
            .OrderByDescending(g => g.Total)
            .ToList();
    }

    public async Task<IReadOnlyList<GroupTotal>> GetSalesByPaymentMethodAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var filas = await _db.Sales
            .AsNoTracking()
            .Where(s => s.Date >= from.Date && s.Date <= to.Date.AddDays(1).AddTicks(-1)
                        && s.Status == SaleStatus.Completed)
            .Select(s => new { s.PaymentMethod, s.Total })
            .ToListAsync(ct);

        return filas
            .GroupBy(f => f.PaymentMethod is PaymentMethod.DebitCard or PaymentMethod.CreditCard or PaymentMethod.Card
                ? PaymentMethod.Card : f.PaymentMethod)
            .Select(g => new GroupTotal
            {
                Label = g.Key switch
                {
                    PaymentMethod.Cash => "Efectivo",
                    PaymentMethod.Card => "Tarjeta",
                    PaymentMethod.Transfer => "Transferencia",
                    PaymentMethod.Qr => "QR",
                    _ => g.Key.ToString()
                },
                Count = g.Count(),
                Total = g.Sum(f => f.Total)
            })
            .OrderByDescending(g => g.Total)
            .ToList();
    }

    public async Task<(decimal Total, decimal Profit)> GetTotalsAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var sales = await WithSale(from, to).ToListAsync(ct);
        return (sales.Sum(s => s.Total), sales.Sum(s => s.Profit));
    }

    // ==================== Helpers privados ====================

    private IQueryable<Sale> WithSale(DateTime from, DateTime to)
        => _db.Sales.AsNoTracking()
            .Where(s => s.Date >= from.Date && s.Date <= to.Date.AddDays(1).AddTicks(-1)
                        && s.Status == SaleStatus.Completed);

    /// <summary>
    /// Trae las líneas de venta (con su fecha) para agregarlas en memoria.
    /// </summary>
    private async Task<List<(string Description, int Quantity, decimal LineTotal)>> FetchSaleItemsAsync(
        DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = from s in _db.Sales.AsNoTracking()
                    join i in _db.SaleItems.AsNoTracking() on s.Id equals i.SaleId
                    where s.Status == SaleStatus.Completed
                    select new { s.Date, i.Description, i.Quantity, i.LineTotal };

        if (from.HasValue)
        {
            var f = from.Value.Date;
            query = query.Where(x => x.Date >= f);
        }

        if (to.HasValue)
        {
            var t = to.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(x => x.Date <= t);
        }

        var rows = await query.ToListAsync(ct);

        return rows.Select(r => (r.Description, r.Quantity, r.LineTotal)).ToList();
    }
}
