using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de respaldo y restauración de la base de datos SQLite.
/// </summary>
public interface IBackupService
{
    string DefaultBackupFolder { get; }
    Task<string> CreateBackupAsync(CancellationToken ct = default);
    Task<bool> RestoreBackupAsync(string backupPath, CancellationToken ct = default);
    Task RunAutoBackupIfNeededAsync(CancellationToken ct = default);
    IReadOnlyList<string> ListBackups();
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

    /// <summary>Carpeta predeterminada de respaldos: Documentos\MiniMarketPro\Backups.</summary>
    public string DefaultBackupFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "MiniMarketPro", "Backups");

    /// <summary>
    /// Crea una copia de seguridad de la base de datos (con nombre con fecha y hora).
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
            Directory.CreateDirectory(folder);

            var lastBackup = Directory.GetFiles(folder, "minimarketpro_*.db")
                .Select(File.GetCreationTime)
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

    public IReadOnlyList<string> ListBackups()
    {
        var folder = DefaultBackupFolder;
        if (!Directory.Exists(folder)) return Array.Empty<string>();

        return Directory.GetFiles(folder, "minimarketpro_*.db")
            .OrderByDescending(File.GetCreationTime)
            .ToList();
    }
}