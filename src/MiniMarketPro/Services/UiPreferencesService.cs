using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using MiniMarketPro.Data;

namespace MiniMarketPro.Services;

public class UiPreferences
{
    /// <summary>Escala de la interfaz en porcentaje (100 = normal).</summary>
    public int UiScalePercent { get; set; } = 100;
}

public interface IUiPreferencesService
{
    UiPreferences Current { get; }
    void Load();
    void Save();
    void ApplyScale(int percent);
    event EventHandler<int>? ScaleChanged;
}

public class UiPreferencesService : IUiPreferencesService
{
    private static readonly string FilePath =
        Path.Combine(DatabaseConfig.DataFolder, "ui-preferences.json");

    public UiPreferences Current { get; private set; } = new();

    public event EventHandler<int>? ScaleChanged;

    public void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                Current = JsonSerializer.Deserialize<UiPreferences>(json) ?? new UiPreferences();
            }
        }
        catch
        {
            Current = new UiPreferences();
        }

        Current.UiScalePercent = Normalize(Current.UiScalePercent);
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // No crítico: la preferencia de UI no debe romper la app.
        }
    }

    public void ApplyScale(int percent)
    {
        Current.UiScalePercent = Normalize(percent);
        var scale = Current.UiScalePercent / 100.0;

        var app = Application.Current;
        if (app == null) return;

        // Actualiza recursos de tamaño (para estilos que usan DynamicResource)
        app.Resources["AppBaseFontSize"] = Math.Round(13.0 * scale, 1);
        app.Resources["AppFontSizeSmall"] = Math.Round(11.0 * scale, 1);
        app.Resources["AppFontSizeMedium"] = Math.Round(14.0 * scale, 1);
        app.Resources["AppFontSizeLarge"] = Math.Round(16.0 * scale, 1);
        app.Resources["AppFontSizeTitle"] = Math.Round(22.0 * scale, 1);
        app.Resources["DataGridRowHeight"] = Math.Round(38.0 * scale, 0);
        app.Resources["SalesQtyBoxWidth"] = Math.Round(52.0 * scale, 0);
        app.Resources["SalesQtyBoxHeight"] = Math.Round(28.0 * scale, 0);
        app.Resources["SalesQtyColMinWidth"] = Math.Round(100.0 * scale, 0);
        app.Resources["SalesPriceColMinWidth"] = Math.Round(80.0 * scale, 0);
        app.Resources["SalesTotalColMinWidth"] = Math.Round(80.0 * scale, 0);
        app.Resources["SalesRemoveColMinWidth"] = Math.Round(45.0 * scale, 0);

        foreach (Window window in app.Windows)
        {
            // Quitar cualquier transform de escala anterior
            if (window.Content is FrameworkElement content)
                content.LayoutTransform = Transform.Identity;

            // Fuente base heredada (afecta controles sin FontSize explícito)
            window.FontSize = Math.Round(13.0 * scale, 1);
        }

        ScaleChanged?.Invoke(this, Current.UiScalePercent);
    }

    private static int Normalize(int percent)
    {
        if (percent < 80) return 80;
        if (percent > 160) return 160;
        return percent;
    }
}
