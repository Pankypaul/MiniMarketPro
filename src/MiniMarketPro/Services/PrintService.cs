using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de impresión de tickets para impresoras térmicas de 80 mm.
/// </summary>
public interface IPrintService
{
    void PrintTicket(Sale sale, BusinessSettings settings);
    void PrintTicketPreview(Sale sale, BusinessSettings settings);
    string BuildTicketText(Sale sale, BusinessSettings settings);
}

public class PrintService : IPrintService
{
    /// <summary>Ancho del rollo en unidades WPF (80 mm ≈ 3,15 pulgadas ≈ 302 px a 96 dpi).</summary>
    private const double PageWidthPx = 80 / 25.4 * 96; // 302,36 px

    public void PrintTicket(Sale sale, BusinessSettings settings)
    {
        var document = BuildTicketDocument(sale, settings);

        var dialog = new PrintDialog();
        var printerName = settings.PrinterName;

        // Si hay una impresora configurada, se intenta usar esa
        if (!string.IsNullOrWhiteSpace(printerName))
        {
            var server = new LocalPrintServer();
            var queue = server.GetPrintQueues()
                .FirstOrDefault(q => q.FullName.Equals(printerName, StringComparison.OrdinalIgnoreCase));

            if (queue is not null)
                dialog.PrintQueue = queue;
        }

        dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, $"Ticket {sale.Number}");
    }

    public void PrintTicketPreview(Sale sale, BusinessSettings settings)
    {
        var document = BuildTicketDocument(sale, settings);

        var window = new Window
        {
            Title = $"Vista previa del ticket {sale.Number}",
            Width = PageWidthPx + 40,
            Height = 640,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = new FlowDocumentScrollViewer
            {
                Document = document,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            }
        };

        window.ShowDialog();
    }

    public string BuildTicketText(Sale sale, BusinessSettings settings)
    {
        // Texto plano del ticket (útil para depuración y pruebas)
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(settings.BusinessName);
        sb.AppendLine($"Ticket: {sale.Number}");
        sb.AppendLine($"Fecha: {sale.Date:dd-MM-yyyy HH:mm}");
        sb.AppendLine($"Total: ${sale.Total:N0}");
        return sb.ToString();
    }

    /// <summary>
    /// Construye el documento WPF con el formato del ticket (80 mm).
    /// </summary>
    private FlowDocument BuildTicketDocument(Sale sale, BusinessSettings settings)
    {
        var doc = new FlowDocument
        {
            PageWidth = PageWidthPx,
            // NaN = altura automática (crece con el contenido del ticket).
            // ¡OJO! double.PositiveInfinity NO es válido aquí y provoca una excepción.
            PageHeight = double.NaN,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 10,
            TextAlignment = TextAlignment.Left,
            PagePadding = new Thickness(6)
        };

        // Logo del negocio al inicio del ticket
        try
        {
            var logo = new Image
            {
                Source = new System.Windows.Media.Imaging.BitmapImage(
                    new Uri("pack://application:,,,/Assets/logo.png")),
                Height = 48,
                Stretch = System.Windows.Media.Stretch.Uniform
            };

            var logoBlock = new BlockUIContainer(logo)
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };

            doc.Blocks.Add(logoBlock);
        }
        catch
        {
            // Si el logo no está disponible, el ticket se imprime igual.
        }

        AddLine(doc, settings.BusinessName, bold: true, size: 12, align: TextAlignment.Center);
        if (!string.IsNullOrWhiteSpace(settings.Rut))
            AddLine(doc, $"RUT: {settings.Rut}", align: TextAlignment.Center);
        if (!string.IsNullOrWhiteSpace(settings.Address))
            AddLine(doc, settings.Address, align: TextAlignment.Center);
        if (!string.IsNullOrWhiteSpace(settings.Phone))
            AddLine(doc, $"Fono: {settings.Phone}", align: TextAlignment.Center);

        AddLine(doc, "----------------------------------------", align: TextAlignment.Center);
        AddLine(doc, "TICKET DE VENTA", bold: true, align: TextAlignment.Center);
        AddLine(doc, $"N°: {sale.Number}");
        AddLine(doc, $"Fecha: {sale.Date:dd-MM-yyyy HH:mm}");
        AddLine(doc, $"Cajero: {sale.User?.FullName ?? "—"}");
        if (sale.Customer is not null)
            AddLine(doc, $"Cliente: {sale.Customer.Name}");

        AddLine(doc, "----------------------------------------");
        AddLine(doc, "CANT DESCRIPCIÓN             TOTAL", bold: true);

        foreach (var item in sale.Items)
        {
            AddLine(doc, $"{item.Quantity,3} x {Truncate(item.Description, 22),-22} {item.LineTotal,9:N0}");
        }

        AddLine(doc, "----------------------------------------");
        AddLine(doc, $"{"SUBTOTAL",-28}{sale.Subtotal,10:N0}");
        if (sale.Discount > 0)
            AddLine(doc, $"{"DESCUENTO",-28}{sale.Discount,10:N0}");
        AddLine(doc, $"{"TOTAL",-28}{sale.Total,10:N0}", bold: true);
        AddLine(doc, $"Pago: {sale.PaymentMethodName}");

        if (sale.PaymentMethod == PaymentMethod.Cash)
        {
            AddLine(doc, $"{"RECIBIDO",-28}{sale.AmountPaid,10:N0}");
            AddLine(doc, $"{"VUELTO",-28}{sale.Change,10:N0}");
        }

        AddLine(doc, "----------------------------------------");
        AddLine(doc, settings.TicketFooter, bold: true, align: TextAlignment.Center);
        AddLine(doc, "MiniMarket Pro", align: TextAlignment.Center);
        AddLine(doc, " ");
        AddLine(doc, ".", align: TextAlignment.Center); // Corte de papel

        return doc;
    }

    private static void AddLine(FlowDocument doc, string text,
        bool bold = false, double size = 10, TextAlignment align = TextAlignment.Left)
    {
        var paragraph = new Paragraph(new Run(text))
        {
            Margin = new Thickness(0, 0, 0, 2),
            TextAlignment = align
        };

        if (bold || size != 10)
        {
            paragraph.Inlines.Clear();
            var run = new Run(text)
            {
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                FontSize = size
            };
            paragraph.Inlines.Add(run);
        }

        doc.Blocks.Add(paragraph);
    }

    private static string Truncate(string? text, int max)
        => string.IsNullOrEmpty(text) ? string.Empty : text.Length <= max ? text : text[..(max - 1)] + "…";
}