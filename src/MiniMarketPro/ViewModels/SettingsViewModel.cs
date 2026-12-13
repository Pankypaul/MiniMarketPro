using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de configuración: datos del negocio, tema, respaldos y log de errores.
/// </summary>
public partial class SettingsViewModel : ObservableObject, INavigableViewModel
{
    private readonly ISettingsService _settings;
    private readonly IBackupService _backup;
    private readonly ILogService _log;
    private readonly IThemeService _theme;
    private readonly IDialogService _dialogs;

    public SettingsViewModel(
        ISettingsService settings,
        IBackupService backup,
        ILogService log,
        IThemeService theme,
        IDialogService dialogs)
    {
        _settings = settings;
        _backup = backup;
        _log = log;
        _theme = theme;
        _dialogs = dialogs;
    }

    // ==================== Datos del negocio ====================
    [ObservableProperty] private BusinessSettings _settingsModel = new();

    // ==================== Tema ====================
    [ObservableProperty] private bool _isDarkTheme;

    // ==================== Respaldos ====================
    [ObservableProperty] private string _backupStatus = string.Empty;
    [ObservableProperty] private string _backupFolder = string.Empty;
    public ObservableCollection<string> Backups { get; } = new();
    [ObservableProperty] private string? _selectedBackup;

    // ==================== Logs ====================
    public ObservableCollection<AuditLog> Logs { get; } = new();

    [RelayCommand]
    private async Task LoadedAsync()
    {
        SettingsModel = await _settings.GetAsync();
        IsDarkTheme = SettingsModel.Theme == ThemeMode.Dark;
        BackupFolder = string.IsNullOrWhiteSpace(SettingsModel.BackupPath)
            ? _backup.DefaultBackupFolder
            : SettingsModel.BackupPath;

        LoadBackups();
        await LoadLogsAsync();
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    private void LoadBackups()
    {
        Backups.Clear();
        foreach (var file in _backup.ListBackups())
            Backups.Add(Path.GetFileName(file));

        BackupStatus = Backups.Count == 0
            ? "No hay respaldos todavía."
            : $"{Backups.Count} respaldos disponibles.";
    }

    private async Task LoadLogsAsync()
    {
        Logs.Clear();
        foreach (var entry in await _log.GetRecentAsync(100))
            Logs.Add(entry);
    }

    // ==================== Comandos ====================

    [RelayCommand]
    private async Task SaveAsync()
    {
        await _settings.SaveAsync(SettingsModel);
        _dialogs.ShowInfo("Configuración guardada correctamente.", "Configuración");
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _theme.Toggle();
        IsDarkTheme = _theme.Current == ThemeMode.Dark;

        SettingsModel.Theme = _theme.Current;
        _ = _settings.SaveAsync(SettingsModel);
    }

    [RelayCommand]
    private Task SelectLogoAsync()
    {
        var file = _dialogs.OpenFileDialog(
            "Imágenes (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg", "Seleccionar logo");

        if (file is not null)
            SettingsModel.LogoPath = file;

        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task SelectBackupFolderAsync()
    {
        var folder = _dialogs.OpenFolderDialog("Carpeta para respaldos");
        if (folder is null) return;

        SettingsModel.BackupPath = folder;
        BackupFolder = folder;

        await _settings.SaveAsync(SettingsModel);
        LoadBackups();
    }

    [RelayCommand]
    private async Task BackupNowAsync()
    {
        try
        {
            var path = await _backup.CreateBackupAsync();
            BackupStatus = $"Respaldo creado: {Path.GetFileName(path)}";
            LoadBackups();
            _dialogs.ShowInfo($"Respaldo creado en:\n{path}", "Respaldos");
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"No se pudo crear el respaldo: {ex.Message}", "Respaldos");
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (SelectedBackup is null)
        {
            _dialogs.ShowWarning("Selecciona un respaldo de la lista para restaurar.", "Restaurar respaldo");
            return;
        }

        if (!_dialogs.Confirm(
                $"¿Restaurar la base de datos desde '{SelectedBackup}'?\n" +
                "Se recomienda crear un respaldo antes de restaurar.\n\n¿Continuar?",
                "Restaurar respaldo"))
            return;

        var fullPath = Path.Combine(BackupFolder, SelectedBackup);
        var ok = await _backup.RestoreBackupAsync(fullPath);

        if (ok)
        {
            _dialogs.ShowInfo(
                "Base de datos restaurada.\nLa aplicación se cerrará para aplicar los cambios.", "Restaurar respaldo");
            Environment.Exit(0);
        }
        else
        {
            _dialogs.ShowError("No se pudo restaurar el respaldo.", "Restaurar respaldo");
        }
    }

    [RelayCommand]
    private async Task RefreshLogsAsync() => await LoadLogsAsync();
}