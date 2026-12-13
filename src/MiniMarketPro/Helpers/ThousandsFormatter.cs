using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace MiniMarketPro.Helpers;

/// <summary>
/// Formatea montos con separador de miles (punto) mientras el usuario escribe,
/// manteniendo la posición del cursor. Pensado para la pantalla Caja.
/// </summary>
public static class ThousandsFormatter
{
    private static readonly CultureInfo Chilean = CultureInfo.GetCultureInfo("es-CL");

    /// <summary>
    /// Convierte lo escrito en texto con puntos de miles (ej. "50000" → "50.000").
    /// Acepta que el usuario escriba puntos o comas: siempre se normaliza.
    /// </summary>
    public static string Format(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        // Se conservan solo los dígitos (los separadores se regeneran)
        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) return string.Empty;

        // Se eliminan ceros a la izquierda (excepto un "0" suelto)
        digits = digits.TrimStart('0');
        if (digits.Length == 0) return "0";

        return long.TryParse(digits, out var value)
            ? value.ToString("N0", Chilean)
            : digits;
    }

    /// <summary>
    /// Aplica el formato a un TextBox preservando la posición del cursor,
    /// para que el punto de miles no "salte" mientras se escribe.
    /// </summary>
    public static void Apply(TextBox textBox)
    {
        var original = textBox.Text;
        var caret = textBox.CaretIndex;

        // Dígitos escritos antes del cursor (para devolverlo a su lugar)
        var digitsBeforeCaret = original.Take(Math.Min(caret, original.Length)).Count(char.IsDigit);

        var formatted = Format(original);
        if (formatted == original) return;

        textBox.Text = formatted;

        // Recolocar el cursor después de la misma cantidad de dígitos
        var seen = 0;
        var position = 0;
        foreach (var character in formatted)
        {
            position++;
            if (char.IsDigit(character))
            {
                seen++;
                if (seen == digitsBeforeCaret) break;
            }
        }

        textBox.CaretIndex = Math.Min(position, formatted.Length);
    }
}