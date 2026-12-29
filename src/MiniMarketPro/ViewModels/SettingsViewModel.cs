using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>Respaldo listo para mostrar y seleccionar en la pantalla de configuración.</summary>
public sealed class BackupItem
{
    public string FileName { get; init; } = string.Empty;
    public string FullPath { get; init; } = string.Empty;
    public string Folder { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public long SizeBytes { get; init; }
    public bool IsProtectedCopy { get; init; }

    public string DisplayText => $"{CreatedAt:dd-MM-yyyy HH:mm}  ·  {FormatSize(SizeBytes)}" +
                                 (IsProtectedCopy ? "  ·  copia protegida" : string.Empty);

    public string Detail =>
        $"Archivo: {FileName}\n" +
        $"Fecha: {CreatedAt:dd-MM-yyyy HH:mm}\n" +
        $"Tamaño: {FormatSize(SizeBytes)}\n" +
        $"Ubicación: {(IsProtectedCopy ? $"Copia protegida ({Folder})" : Folder)}";

    private static string FormatSize(long bytes)
        => bytes >= 1024 * 1024
            ? $"{bytes / (1024.0 * 1024.0):0.0} MB"
            : $"{Math.Max(1, bytes / 1024)} KB";
}

/// <summary>
/// ViewModel de configuración: datos del negocio, tema, respaldos y log de errores.
/// </summary>
public partial class SettingsViewModel : ObservableObject, INavigableViewModel
{
    private readonly ISettingsService _settings;
    private readonly IBackupService _backup;
    private readonly ILogService _log;
    private readonly IThemeService _theme;
    private readonly IUiPreferencesService _uiPreferences;
    private readonly IDialogService _dialogs;

    public SettingsViewModel(
        ISettingsService settings,
        IBackupService backup,
        ILogService log,
        IThemeService theme,
        IUiPreferencesService uiPreferences,
        IDialogService dialogs)
    {
        _settings = settings;
        _backup = backup;
        _log = log;
        _theme = theme;
        _uiPreferences = uiPreferences;
        _dialogs = dialogs;
    }

    // ==================== Datos del negocio ====================
    [ObservableProperty] private BusinessSettings _settingsModel = new();

    // ==================== Tema ====================
    private bool _suppressThemeChange;
    [ObservableProperty] private bool _isDarkTheme;

    partial void OnIsDarkThemeChanged(bool value)
    {
        if (_suppressThemeChange) return;
        _theme.Apply(value ? ThemeMode.Dark : ThemeMode.Light);
        SettingsModel.Theme = _theme.Current;
        _ = _settings.SaveAsync(SettingsModel);
    }

    // ==================== Tamaño de interfaz ====================
    public record UiScaleOption(string Name, int Percent)
    {
        public override string ToString() => Name;
    }

    public ObservableCollection<UiScaleOption> FontScaleOptions { get; } = new()
    {
        new("Pequeño (90%)", 90),
        new("Normal (100%)", 100),
        new("Grande (115%)", 115),
        new("Muy grande (130%)", 130),
        new("Extra grande (150%)", 150),
    };

    [ObservableProperty] private UiScaleOption? _selectedFontScale;

    partial void OnSelectedFontScaleChanged(UiScaleOption? value)
    {
        if (value is null) return;
        _uiPreferences.ApplyScale(value.Percent);
        _uiPreferences.Save();
    }

    // ==================== Respaldos ====================
    [ObservableProperty] private string _backupStatus = string.Empty;
    [ObservableProperty] private string _backupFolder = string.Empty;
    [ObservableProperty] private bool _isBackupFolderUnsafe;
    [ObservableProperty] private string _backupFolderWarning = string.Empty;
    [ObservableProperty] private string _protectedBackupFolder = string.Empty;
    [ObservableProperty] private string _selectedBackupDetail = string.Empty;
    public ObservableCollection<BackupItem> Backups { get; } = new();
    [ObservableProperty] private BackupItem? _selectedBackup;

    partial void OnSelectedBackupChanged(BackupItem? value)
    {
        SelectedBackupDetail = value?.Detail ?? "Selecciona un respaldo de la lista para ver su detalle y poder restaurarlo.";
    }

    // ==================== Logs ====================
    public ObservableCollection<AuditLog> Logs { get; } = new();

    [RelayCommand]
    private async Task LoadedAsync()
    {
        SettingsModel = await _settings.GetAsync();
        _suppressThemeChange = true;
        IsDarkTheme = SettingsModel.Theme == ThemeMode.Dark;
        _suppressThemeChange = false;
        BackupFolder = string.IsNullOrWhiteSpace(SettingsModel.BackupPath)
            ? _backup.DefaultBackupFolder
            : SettingsModel.BackupPath;
        ProtectedBackupFolder = _backup.ProtectedBackupFolder;
        UpdateFolderWarning();

        var currentScale = _uiPreferences.Current.UiScalePercent;
        SelectedFontScale = FontScaleOptions.FirstOrDefault(o => o.Percent == currentScale)
                            ?? FontScaleOptions.FirstOrDefault(o => o.Percent == 100);

        await LoadBackupsAsync();
        await LoadLogsAsync();
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    private void UpdateFolderWarning()
    {
        IsBackupFolderUnsafe = _backup.IsUnsafeFolder(BackupFolder);
        BackupFolderWarning = IsBackupFolderUnsafe
            ? "⚠ Esta carpeta es fácil de borrar (Escritorio, Documentos o raíz). Puedes cambiarla con «Elegir carpeta…». " +
              "De todos modos, cada respaldo también se guarda en una copia protegida."
            : string.Empty;
    }

    private async Task LoadBackupsAsync()
    {
        var previousPath = SelectedBackup?.FullPath;
        var entries = await _backup.ListBackupsAsync();

        Backups.Clear();
        foreach (var entry in entries)
        {
            Backups.Add(new BackupItem
            {
                FileName = entry.FileName,
                FullPath = entry.FullPath,
                Folder = entry.Folder,
                CreatedAt = entry.CreatedAt,
                SizeBytes = entry.SizeBytes,
                IsProtectedCopy = entry.IsProtectedCopy
            });
        }

        SelectedBackup = Backups.FirstOrDefault(b => b.FullPath == previousPath) ?? Backups.FirstOrDefault();

        BackupStatus = Backups.Count == 0
            ? "Todavía no hay respaldos. Pulsa «Crear respaldo ahora» para hacer tu primera copia."
            : $"{Backups.Count} respaldo(s) disponible(s) · Más reciente: {Backups[0].CreatedAt:dd-MM-yyyy HH:mm}";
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
        _suppressThemeChange = true;
        _theme.Toggle();
        IsDarkTheme = _theme.Current == ThemeMode.Dark;
        _suppressThemeChange = false;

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

    /// <summary>Paso 1: elegir dónde se guardan los respaldos visibles.</summary>
    [RelayCommand]
    private async Task ChooseBackupFolderAsync()
    {
        var folder = _dialogs.OpenFolderDialog("¿Dónde quieres dejar tus respaldos?");
        if (folder is null) return;

        SettingsModel.BackupPath = folder;
        BackupFolder = folder;
        UpdateFolderWarning();

        await _settings.SaveAsync(SettingsModel);
        await LoadBackupsAsync();

        _dialogs.ShowInfo(
            $"Carpeta elegida para los respaldos:\n{folder}\n\n" +
            $"Además, se guardará una copia protegida en:\n{ProtectedBackupFolder}",
            "Ubicación de respaldos");
    }

    /// <summary>Paso 2: crear una copia ahora.</summary>
    [RelayCommand]
    private async Task CreateBackupAsync()
    {
        try
        {
            var path = await _backup.CreateBackupAsync();
            await LoadBackupsAsync();

            _dialogs.ShowInfo(
                "Respaldo creado correctamente.\n\n" +
                $"Carpeta elegida:\n{path}\n\n" +
                $"Copia protegida (no se borra aunque borres la otra):\n{ProtectedBackupFolder}",
                "Respaldo creado");
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"No se pudo crear el respaldo: {ex.Message}", "Respaldos");
        }
    }

    /// <summary>Paso 3: restaurar el respaldo seleccionado, con copia de seguridad previa.</summary>
    [RelayCommand]
    private async Task RestoreSelectedBackupAsync()
    {
        var item = SelectedBackup;
        if (item is null)
        {
            _dialogs.ShowWarning("Primero selecciona un respaldo de la lista.", "Restaurar respaldo");
            return;
        }

        if (!_dialogs.Confirm(
                $"Se restaurará este respaldo:\n\n{item.Detail}\n\n" +
                "Antes se creará AUTOMÁTICAMENTE un respaldo de seguridad de los datos actuales.\n" +
                "Al terminar, la aplicación se cerrará para aplicar los cambios.\n\n¿Continuar?",
                "Restaurar respaldo"))
            return;

        try
        {
            await _backup.CreateBackupAsync();
        }
        catch (Exception ex)
        {
            _dialogs.ShowError(
                $"No se pudo crear el respaldo de seguridad previo: {ex.Message}\n" +
                "La restauración se canceló para proteger tus datos.",
                "Restaurar respaldo");
            return;
        }

        var ok = await _backup.RestoreBackupAsync(item.FullPath);

        if (ok)
        {
            _dialogs.ShowInfo(
                "Base de datos restaurada.\n" +
                "Se creó un respaldo de tus datos anteriores antes de restaurar.\n\n" +
                "La aplicación se cerrará ahora para aplicar los cambios.",
                "Restaurar respaldo");
            Environment.Exit(0);
        }
        else
        {
            await LoadBackupsAsync();
            _dialogs.ShowError("No se pudo restaurar el respaldo seleccionado.", "Restaurar respaldo");
        }
    }

    [RelayCommand]
    private async Task RefreshLogsAsync() => await LoadLogsAsync();
}
