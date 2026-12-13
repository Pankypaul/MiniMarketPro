using System.Globalization;
using System.Text;

namespace MiniMarketPro.Helpers;

/// <summary>
/// Utilidades para validar y formatear el RUT chileno (con dígito verificador).
/// </summary>
public static class RutValidator
{
    /// <summary>
    /// Limpia un RUT dejando solo números y la letra K (sin puntos ni guion).
    /// </summary>
    public static string Clean(string? rut)
    {
        if (string.IsNullOrWhiteSpace(rut)) return string.Empty;

        var sb = new StringBuilder();
        foreach (var c in rut.Trim().ToUpperInvariant())
        {
            if (char.IsDigit(c) || c == 'K')
                sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>
    /// Formatea un RUT como 12.345.678-9. Devuelve el valor original si no es válido.
    /// </summary>
    public static string Format(string? rut)
    {
        var clean = Clean(rut);
        if (clean.Length < 2) return rut?.Trim() ?? string.Empty;

        var dv = clean[^1..];
        var number = clean[..^1];
        if (!long.TryParse(number, out _)) return rut?.Trim() ?? string.Empty;

        return $"{number:#,##0}".Replace(",", ".") + "-" + dv;
    }

    /// <summary>
    /// Calcula el dígito verificador para un número de RUT dado.
    /// </summary>
    public static char CalculateDv(string rutNumber)
    {
        var clean = Clean(rutNumber);
        long sum = 0, multiplier = 2;

        for (var i = clean.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(clean[i])) return '0';
            sum += (clean[i] - '0') * multiplier;
            multiplier = multiplier == 7 ? 2 : multiplier + 1;
        }

        var remainder = 11 - (sum % 11);
        return remainder switch
        {
            11 => '0',
            10 => 'K',
            _ => (char)('0' + remainder)
        };
    }

    /// <summary>
    /// Valida que el RUT tenga el dígito verificador correcto.
    /// </summary>
    public static bool IsValid(string? rut)
    {
        var clean = Clean(rut);
        if (clean.Length < 2) return false;

        var dv = clean[^1];
        var number = clean[..^1];

        if (number.Length == 0 || !long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            return false;

        return CalculateDv(number) == dv;
    }
}