using System.Globalization;
using System.Windows.Data;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;

namespace MiniMarketPro.Converters;

/// <summary>
/// Convierte un monto decimal a texto con formato de moneda chilena.
/// </summary>
public sealed class CurrencyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is decimal amount ? FormatHelper.Currency(amount) : "$ 0";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => FormatHelper.TryParseDecimal(value?.ToString(), out var result) ? result : 0m;
}

/// <summary>
/// Convierte el nivel de stock en un color de advertencia.
/// </summary>
public sealed class StockLevelToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not StockLevel level) return "Transparent";

        return level switch
        {
            StockLevel.Out => "#DC2626",
            StockLevel.Low => "#D97706",
            _ => "#16A34A"
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => StockLevel.Ok;
}

/// <summary>
/// Convierte el nivel de stock en su etiqueta legible.
/// </summary>
public sealed class StockLevelToLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            StockLevel.Out => "Sin stock",
            StockLevel.Low => "Stock bajo",
            _ => "Normal"
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => StockLevel.Ok;
}