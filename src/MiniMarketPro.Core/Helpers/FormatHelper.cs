using System.Globalization;

namespace MiniMarketPro.Helpers;

/// <summary>
/// Utilidades de formato para montos, fechas y números (cultura chilena).
/// </summary>
public static class FormatHelper
{
    /// <summary>Cultura de formato utilizada por la aplicación.</summary>
    public static CultureInfo Culture => CultureInfo.GetCultureInfo("es-CL");

    /// <summary>Formatea un monto como pesos chilenos: $ 12.990.</summary>
    public static string Currency(decimal amount)
        => string.Format(Culture, "{0:$ #,##0}", amount);

    /// <summary>Formatea un monto existoso: $ 3.450.</summary>
    public static string CurrencyShort(decimal amount)
        => string.Format(Culture, "{0:$ #,##0}", amount);

    /// <summary>Formatea un porcentaje: 19,00 %.</summary>
    public static string Percent(decimal value)
        => string.Format(Culture, "{0:0.##} %", value).Replace(".", ",");

    /// <summary>Formatea una fecha corta: 11-12-2026.</summary>
    public static string Date(DateTime date)
        => date.ToString("dd-MM-yyyy", Culture);

    /// <summary>Formatea una fecha y hora: 11-12-2026 21:30.</summary>
    public static string DateTime(DateTime date)
        => date.ToString("dd-MM-yyyy HH:mm", Culture);

    /// <summary>Formatea solo la hora: 21:30.</summary>
    public static string Time(DateTime date)
        => date.ToString("HH:mm", Culture);

    /// <summary>Convierte un texto ingresado por el usuario a decimal (acepta coma o punto).</summary>
    public static bool TryParseDecimal(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var cleaned = text.Trim().Replace(" ", "");
        return decimal.TryParse(cleaned, NumberStyles.Any, Culture, out value)
            || decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Convierte un texto ingresado por el usuario a entero.</summary>
    public static bool TryParseInt(string? text, out int value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return int.TryParse(text.Trim(), NumberStyles.Any, Culture, out value)
            || int.TryParse(text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }
}