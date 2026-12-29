using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

/// <summary>Información de un archivo de respaldo disponible.</summary>
public sealed class BackupEntry
{
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public string Folder { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }
    public bool IsProtectedCopy { get; set; }
}

/// <summary>
/// Servicio de respaldo y restauración de la base de datos SQLite.
/// </summary>
public interface IBackupService
{
    /// <summary>Carpeta segura predeterminada (dentro de los datos protegidos de la aplicación).</summary>
    string DefaultBackupFolder { get; }

    /// <summary>Carpeta donde siempre se guarda una copia protegida de cada respaldo.</summary>
    string ProtectedBackupFolder { get; }

    /// <summary>Indica si una carpeta es riesgosa (Escritorio, raíz, temporales).</summary>
    bool IsUnsafeFolder(string folder);

    Task<string> CreateBackupAsync(CancellationToken ct = default);
    Task<bool> RestoreBackupAsync(string backupPath, CancellationToken ct = default);
    Task RunAutoBackupIfNeededAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BackupEntry>> ListBackupsAsync(CancellationToken ct = default);
}

public class BackupService : IBackupService
{
    private readonly AppDbContext _db;
    private readonly ISettingsService _settings;
    private readonly ILogService _log;

    public BackupService(AppDbContext db, ISettingsService settings, ILogService log)
    {
        _db = db;
        _settings = settings;
        _log = log;
    }

    /// <summary>
    /// Carpeta segura: %LOCALAPPDATA%\MiniMarketPro\Respaldos (no está en el Escritorio).
    /// </summary>
    public string DefaultBackupFolder => ProtectedBackupFolder;

    /// <summary>
    /// Copia protegida que nunca se reemplaza por la carpeta elegida por el usuario.
    /// </summary>
    public string ProtectedBackupFolder => Path.Combine(DatabaseConfig.DataFolder, "Respaldos");

    public bool IsUnsafeFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return false;

        string normalized;
        try
        {
            normalized = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return false;
        }

        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var publicDesktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        var temp = Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var root = Path.GetPathRoot(normalized);

        var risky = new[]
        {
            desktop, publicDesktop, temp,
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            root
        }.Where(p => !string.IsNullOrWhiteSpace(p))
         .Select(p => Path.GetFullPath(p!).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        return risky.Any(p => normalized.Equals(p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Crea una copia de seguridad con fecha y hora. Siempre se guarda además
    /// una copia protegida en la carpeta interna de la aplicación, aunque el usuario
    /// elija otra carpeta (por ejemplo, el Escritorio) y luego la borre.
    /// </summary>
    public async Task<string> CreateBackupAsync(CancellationToken ct = default)
    {
        var settings = await _settings.GetAsync(ct);
        var folder = string.IsNullOrWhiteSpace(settings.BackupPath) ? DefaultBackupFolder : settings.BackupPath;
        Directory.CreateDirectory(folder);

        var connectionString = _db.Database.GetConnectionString()
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión.");

        // Fuerza la escritura del WAL al archivo principal antes de copiar
        await _db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);", ct);

        var target = Path.Combine(folder, $"minimarketpro_{DateTime.Now:yyyyMMdd_HHmmss}.db");

        using var source = new SqliteConnection(connectionString);
        await source.OpenAsync(ct);

        using var destination = new SqliteConnection($"Data Source={target}");
        await destination.OpenAsync(ct);

        // API de respaldo online de SQLite
        source.BackupDatabase(destination);

        // Copia protegida automática (si el usuario eligió otra carpeta)
        var protectedFolder = ProtectedBackupFolder;
        var protectedPath = Path.Combine(protectedFolder, Path.GetFileName(target));
        if (!string.Equals(Path.GetFullPath(folder), Path.GetFullPath(protectedFolder), StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(protectedFolder);
            File.Copy(target, protectedPath, overwrite: true);
        }

        _log.Info("Respaldos", $"Respaldo creado: {target}");
        return target;
    }

    /// <summary>
    /// Restaura la base de datos desde un archivo de respaldo.
    /// </summary>
    public async Task<bool> RestoreBackupAsync(string backupPath, CancellationToken ct = default)
    {
        if (!File.Exists(backupPath)) return false;

        var connectionString = _db.Database.GetConnectionString()
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión.");

        try
        {
            // Cierra las conexiones abiertas del contexto
            await _db.Database.CloseConnectionAsync();

            using var source = new SqliteConnection($"Data Source={backupPath};Mode=ReadOnly");
            await source.OpenAsync(ct);

            using var destination = new SqliteConnection(connectionString);
            await destination.OpenAsync(ct);

            source.BackupDatabase(destination);

            _log.Warning("Respaldos", $"Base de datos restaurada desde: {backupPath}");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error("Respaldos", "Error al restaurar el respaldo.", ex);
            return false;
        }
    }

    /// <summary>
    /// Ejecuta un respaldo automático si está activado y corresponde según el intervalo.
    /// </summary>
    public async Task RunAutoBackupIfNeededAsync(CancellationToken ct = default)
    {
        try
        {
            var settings = await _settings.GetAsync(ct);
            if (!settings.AutoBackupEnabled) return;

            var folder = string.IsNullOrWhiteSpace(settings.BackupPath) ? DefaultBackupFolder : settings.BackupPath;
            var backups = await ListBackupsAsync(ct);
            var lastBackup = backups
                .Select(b => b.CreatedAt)
                .DefaultIfEmpty(DateTime.MinValue)
                .Max();

            if ((DateTime.Now - lastBackup).TotalDays >= Math.Max(1, settings.AutoBackupIntervalDays))
            {
                await CreateBackupAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Respaldos", "Error en el respaldo automático.", ex);
        }
    }

    /// <summary>
    /// Lista los respaldos de la carpeta elegida y de la copia protegida,
    /// sin repetir archivos. Los de la copia protegida sirven de respaldo
    /// aunque el usuario haya borrado el archivo de la carpeta visible.
    /// </summary>
    public async Task<IReadOnlyList<BackupEntry>> ListBackupsAsync(CancellationToken ct = default)
    {
        var settings = await _settings.GetAsync(ct);
        var chosen = string.IsNullOrWhiteSpace(settings.BackupPath) ? DefaultBackupFolder : settings.BackupPath;
        var protectedFolder = ProtectedBackupFolder;

        var entries = new Dictionary<string, BackupEntry>(StringComparer.OrdinalIgnoreCase);

        void Collect(string folder, bool isProtected)
        {
            if (!Directory.Exists(folder)) return;
            foreach (var file in Directory.GetFiles(folder, "minimarketpro_*.db"))
            {
                var name = Path.GetFileName(file);
                var info = new FileInfo(file);
                var entry = new BackupEntry
                {
                    FileName = name,
                    FullPath = file,
                    Folder = folder,
                    CreatedAt = info.LastWriteTime,
                    SizeBytes = info.Length,
                    IsProtectedCopy = isProtected
                };

                // Preferir el archivo de la carpeta elegida; si no existe, usar el protegido.
                if (!entries.TryGetValue(name, out var existing) || (!existing.IsProtectedCopy && isProtected == false))
                    entries[name] = entry;
            }
        }

        Collect(chosen, false);
        Collect(protectedFolder, true);

        return entries.Values
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
    }
}
