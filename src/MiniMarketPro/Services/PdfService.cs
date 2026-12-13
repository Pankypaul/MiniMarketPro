using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de generación de reportes en PDF (QuestPDF).
/// </summary>
public interface IPdfService
{
    void GenerateTableReport(
        string filePath,
        string title,
        string subtitle,
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<object?>> rows,
        IReadOnlyList<string>? footerNotes = null);
}

public class PdfService : IPdfService
{
    private static readonly string BrandColor = Colors.Blue.Medium;
    private static readonly string HeaderTextColor = Colors.White;

    public PdfService()
    {
        // QuestPDF requiere configurar la licencia (Community = gratuita para uso no comercial/pequeñas empresas)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>
    /// Genera un PDF con una tabla formateada (usado por todos los reportes).
    /// </summary>
    public void GenerateTableReport(
        string filePath,
        string title,
        string subtitle,
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<object?>> rows,
        IReadOnlyList<string>? footerNotes = null)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(style => style.FontSize(9));

                // Encabezado
                page.Header().Column(column =>
                {
                    column.Item().Background(BrandColor).Padding(8)
                        .Text(title).FontSize(14).Bold().FontColor(HeaderTextColor);

                    column.Item().PaddingTop(4)
                        .Text(subtitle).FontSize(9).FontColor(Colors.Grey.Darken2);
                });

                // Contenido: tabla
                page.Content().PaddingVertical(10).Table(table =>
                {
                    // Definición de columnas proporcionales
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var _ in headers)
                            columns.RelativeColumn();
                    });

                    // Cabecera de tabla
                    table.Header(header =>
                    {
                        foreach (var headerText in headers)
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4)
                                .Text(headerText).Bold();
                        }
                    });

                    // Filas
                    foreach (var row in rows)
                    {
                        for (var i = 0; i < row.Count && i < headers.Count; i++)
                        {
                            var cell = table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(3);
                            var value = row[i]?.ToString() ?? string.Empty;

                            // Alinea a la derecha si el valor parece numérico
                            if (decimal.TryParse(value, System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.CurrentCulture, out _))
                            {
                                cell.AlignRight().Text(value);
                            }
                            else
                            {
                                cell.AlignLeft().Text(value);
                            }
                        }
                    }
                });

                // Pie de página
                page.Footer().Column(column =>
                {
                    if (footerNotes is not null)
                    {
                        foreach (var note in footerNotes)
                            column.Item().Text(note).FontSize(8).FontColor(Colors.Grey.Darken1);
                    }

                    column.Item().PaddingTop(6).AlignCenter()
                        .Text(text =>
                        {
                            text.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                            text.Span("Generado por MiniMarket Pro · ");
                            text.Span(DateTime.Now.ToString("dd-MM-yyyy HH:mm"));
                            text.Span(" · Página ");
                            text.CurrentPageNumber();
                            text.Span(" de ");
                            text.TotalPages();
                        });
                });
            });
        });

        document.GeneratePdf(filePath);
    }
}