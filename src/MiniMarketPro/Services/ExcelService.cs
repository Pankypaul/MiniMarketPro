using ClosedXML.Excel;
using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de importación y exportación a Excel (ClosedXML).
/// </summary>
public interface IExcelService
{
    void ExportProducts(string filePath, IReadOnlyList<Product> products);
    ImportProductsResult ImportProducts(string filePath);
    void ExportSales(string filePath, IReadOnlyList<Sale> sales);
    void ExportPurchases(string filePath, IReadOnlyList<Purchase> purchases);
    void ExportGenericReport(string filePath, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows);
}

/// <summary>Resultado de importar productos desde Excel.</summary>
public class ImportProductsResult
{
    public int Imported { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; set; } = new();

    /// <summary>Productos válidos listos para persistir.</summary>
    public List<ParsedProduct> Products { get; set; } = new();
}

public class ExcelService : IExcelService
{
    // ==================== Productos ====================

    public void ExportProducts(string filePath, IReadOnlyList<Product> products)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Inventario");

        var headers = new[] { "Código", "Código de barras", "Nombre", "Categoría", "Marca",
                              "Precio compra", "Precio venta", "Stock", "Stock mínimo", "IVA %", "Estado" };

        for (var i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        foreach (var p in products)
        {
            ws.Cell(row, 1).Value = p.Code;
            ws.Cell(row, 2).Value = p.Barcode ?? string.Empty;
            ws.Cell(row, 3).Value = p.Name;
            ws.Cell(row, 4).Value = p.Category?.Name ?? string.Empty;
            ws.Cell(row, 5).Value = p.Brand;
            ws.Cell(row, 6).Value = p.PurchasePrice;
            ws.Cell(row, 7).Value = p.SalePrice;
            ws.Cell(row, 8).Value = p.Stock;
            ws.Cell(row, 9).Value = p.MinStock;
            ws.Cell(row, 10).Value = p.TaxRate;
            ws.Cell(row, 11).Value = p.IsActive ? "Activo" : "Inactivo";
            row++;
        }

        ws.Row(1).Style.Font.Bold = true;
        ws.Row(1).Style.Fill.BackgroundColor = XLColor.FromArgb(0x1F, 0x5C, 0xBF);
        ws.Row(1).Style.Font.FontColor = XLColor.White;
        ws.Columns().AdjustToContents();

        workbook.SaveAs(filePath);
    }

    /// <summary>
    /// Importa productos desde un archivo Excel con el formato de exportación.
    /// Devuelve el resumen de filas importadas y errores encontrados.
    /// </summary>
    public ImportProductsResult ImportProducts(string filePath)
    {
        var result = new ImportProductsResult();

        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheets.First();

        var headerRow = ws.Row(1);
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastColumn = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

        for (var col = 1; col <= lastColumn; col++)
        {
            var header = headerRow.Cell(col).GetString().Trim();
            if (!string.IsNullOrWhiteSpace(header) && !columns.ContainsKey(header))
                columns[header] = col;
        }

        var rows = ws.RowsUsed().Skip(1);
        foreach (var row in rows)
        {
            var rowNumber = row.RowNumber();

            string Get(string name)
            {
                if (!columns.TryGetValue(name, out var col)) return string.Empty;
                var cell = row.Cell(col);
                return cell.IsEmpty() ? string.Empty : cell.GetString().Trim();
            }

            try
            {
                var code = Get("Código");
                var name = Get("Nombre");

                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                {
                    result.Errors.Add($"Fila {rowNumber}: falta el código o el nombre.");
                    result.Skipped++;
                    continue;
                }

                if (!Helpers.FormatHelper.TryParseDecimal(Get("Precio compra"), out var purchasePrice))
                    purchasePrice = 0m;

                if (!Helpers.FormatHelper.TryParseDecimal(Get("Precio venta"), out var salePrice))
                {
                    result.Errors.Add($"Fila {rowNumber}: precio de venta inválido.");
                    result.Skipped++;
                    continue;
                }

                _ = int.TryParse(Get("Stock"), out var stock);
                _ = int.TryParse(Get("Stock mínimo"), out var minStock);
                _ = decimal.TryParse(Get("IVA %"), out var taxRate);
                var status = Get("Estado");
                var isActive = string.IsNullOrWhiteSpace(status) || status.Equals("Activo", StringComparison.OrdinalIgnoreCase);
                var categoryName = Get("Categoría");

                if (taxRate == 0m) taxRate = 19m;

                result.Products.Add(new ParsedProduct
                {
                    Code = code,
                    Barcode = Get("Código de barras"),
                    Name = name,
                    Brand = Get("Marca"),
                    CategoryName = categoryName,
                    PurchasePrice = purchasePrice,
                    SalePrice = salePrice,
                    Stock = stock,
                    MinStock = minStock == 0 ? 5 : minStock,
                    TaxRate = taxRate,
                    IsActive = isActive
                });

                result.Imported++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Fila {rowNumber}: {ex.Message}");
                result.Skipped++;
            }
        }

        return result;
    }

    /// <summary>Productos parseados pendientes de guardar en la base de datos.</summary>
    public List<ParsedProduct> ParsedProducts { get; } = new();

    // ==================== Ventas y compras ====================

    public void ExportSales(string filePath, IReadOnlyList<Sale> sales)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Ventas");

        var headers = new[] { "N° venta", "Fecha", "Usuario", "Cliente", "Método de pago",
                              "Subtotal", "Descuento", "Total", "Ganancia", "Estado" };

        for (var i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        foreach (var s in sales)
        {
            ws.Cell(row, 1).Value = s.Number;
            ws.Cell(row, 2).Value = s.Date.ToString("dd-MM-yyyy HH:mm");
            ws.Cell(row, 3).Value = s.User?.FullName ?? "—";
            ws.Cell(row, 4).Value = s.Customer?.Name ?? "Cliente general";
            ws.Cell(row, 5).Value = s.PaymentMethodName;
            ws.Cell(row, 6).Value = s.Subtotal;
            ws.Cell(row, 7).Value = s.Discount;
            ws.Cell(row, 8).Value = s.Total;
            ws.Cell(row, 9).Value = s.Profit;
            ws.Cell(row, 10).Value = s.StatusName;
            row++;
        }

        ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }

    public void ExportPurchases(string filePath, IReadOnlyList<Purchase> purchases)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Compras");

        var headers = new[] { "N° compra", "Fecha", "Proveedor", "Documento", "Total", "Observaciones" };
        for (var i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        foreach (var p in purchases)
        {
            ws.Cell(row, 1).Value = p.Number;
            ws.Cell(row, 2).Value = p.Date.ToString("dd-MM-yyyy HH:mm");
            ws.Cell(row, 3).Value = p.Supplier?.Name ?? "—";
            ws.Cell(row, 4).Value = p.InvoiceNumber;
            ws.Cell(row, 5).Value = p.Total;
            ws.Cell(row, 6).Value = p.Notes;
            row++;
        }

        ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }

    // ==================== Reportes genéricos ====================

    public void ExportGenericReport(
        string filePath, string sheetName, IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<object?>> rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(sheetName);

        for (var i = 0; i < headers.Count; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        foreach (var values in rows)
        {
            for (var i = 0; i < values.Count; i++)
                ws.Cell(row, i + 1).Value = values[i]?.ToString() ?? string.Empty;
            row++;
        }

        ws.Row(1).Style.Font.Bold = true;
        ws.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }
}

/// <summary>Producto leído desde Excel, pendiente de persistir.</summary>
public class ParsedProduct
{
    public string Code { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public int Stock { get; set; }
    public int MinStock { get; set; } = 5;
    public decimal TaxRate { get; set; } = 19m;
    public bool IsActive { get; set; } = true;
}