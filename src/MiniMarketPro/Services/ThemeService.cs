using System.Windows;
using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de temas visuales (claro / oscuro).
/// </summary>
public interface IThemeService
{
    ThemeMode Current { get; }
    void Apply(ThemeMode mode);
    void Toggle();
    event EventHandler<ThemeMode>? ThemeChanged;
}

public class ThemeService : IThemeService
{
    private const string DarkUri = "pack://application:,,,/Resources/Themes/Dark.xaml";
    private const string LightUri = "pack://application:,,,/Resources/Themes/Light.xaml";

    public ThemeMode Current { get; private set; } = ThemeMode.Light;

    public event EventHandler<ThemeMode>? ThemeChanged;

    public void Apply(ThemeMode mode)
    {
        Current = mode;

        var app = Application.Current;
        if (app is null) return;

        var newUri = new Uri(mode == ThemeMode.Dark ? DarkUri : LightUri, UriKind.Absolute);
        var newDict = new ResourceDictionary { Source = newUri };

        // Reemplaza SOLO el diccionario de tema (índice conocido), conservando estilos globales.
        var existingIndex = -1;
        for (var i = 0; i < app.Resources.MergedDictionaries.Count; i++)
        {
            var src = app.Resources.MergedDictionaries[i].Source?.OriginalString ?? string.Empty;
            if (src.EndsWith("Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                src.EndsWith("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase))
            {
                existingIndex = i;
                break;
            }
        }

        if (existingIndex >= 0)
        {
            app.Resources.MergedDictionaries[existingIndex] = newDict;
        }
        else
        {
            app.Resources.MergedDictionaries.Add(newDict);
        }

        ThemeChanged?.Invoke(this, mode);
    }

    public void Toggle() => Apply(Current == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
}