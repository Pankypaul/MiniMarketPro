using System.Windows;

namespace MiniMarketPro.Helpers;

/// <summary>
/// Utilidad centralizada para mostrar diálogos con la ventana principal como dueña.
/// Evita el error "no se puede establecer Owner en una ventana que no se ha mostrado"
/// (WPF mantenía como MainWindow la ventana de login ya cerrada).
/// </summary>
public static class WindowHelper
{
    /// <summary>
    /// Ventana principal visible actual (null si aún no se ha mostrado ninguna).
    /// </summary>
    public static Window? MainWindow =>
        Application.Current?.Windows
            .OfType<Views.MainWindow>()
            .FirstOrDefault(w => w.IsVisible);

    /// <summary>
    /// Muestra un diálogo asignándole como dueña la ventana principal visible.
    /// </summary>
    public static bool? ShowDialog(Window dialog)
    {
        var owner = MainWindow;
        if (owner is not null && !ReferenceEquals(owner, dialog))
            dialog.Owner = owner;

        return dialog.ShowDialog();
    }
}