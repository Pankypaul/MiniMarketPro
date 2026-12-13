using Microsoft.Win32;
using System.Windows.Controls;
using System.Windows;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicios de interacción con el usuario (mensajes, confirmaciones, selectores de archivo).
/// </summary>
public interface IDialogService
{
    void ShowInfo(string message, string title = "Información");
    void ShowWarning(string message, string title = "Advertencia");
    void ShowError(string message, string title = "Error");
    bool Confirm(string message, string title = "Confirmar");
    string? OpenFileDialog(string filter, string title = "Seleccionar archivo");
    string? SaveFileDialog(string filter, string defaultName, string title = "Guardar archivo");
    string? OpenFolderDialog(string title = "Seleccionar carpeta");
    bool ShowPrintDialog(out string? printerName);
}

public class DialogService : IDialogService
{
    public void ShowInfo(string message, string title = "Información")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowWarning(string message, string title = "Advertencia")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowError(string message, string title = "Error")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string message, string title = "Confirmar")
        => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public string? OpenFileDialog(string filter, string title = "Seleccionar archivo")
    {
        var dialog = new OpenFileDialog { Filter = filter, Title = title, CheckFileExists = true };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveFileDialog(string filter, string defaultName, string title = "Guardar archivo")
    {
        var dialog = new SaveFileDialog { Filter = filter, Title = title, FileName = defaultName };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenFolderDialog(string title = "Seleccionar carpeta")
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public bool ShowPrintDialog(out string? printerName)
    {
        var dialog = new PrintDialog();
        var result = dialog.ShowDialog() == true;
        printerName = result ? dialog.PrintQueue?.FullName : null;
        return result;
    }
}