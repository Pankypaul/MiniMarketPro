using System.IO;
using MiniMarketPro.Data;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de registro de eventos y errores (log en archivo + base de datos).
/// </summary>
public interface ILogService
{
    void Info(string action, string message);
    void Warning(string action, string message);
    void Error(string action, string message, Exception? exception = null);
    Task<IReadOnlyList<AuditLog>> GetRecentAsync(int count = 200, CancellationToken ct = default);
    Task CleanupAsync(CancellationToken ct = default);
    string LogDirectory { get; }
}

public class LogService : ILogService
{
    private readonly IAuditLogRepository _repository;
    private readonly ISessionShim _session;

    public LogService(IAuditLogRepository repository, ISessionShim session)
    {
        _repository = repository;
        _session = session;
    }

    /// <summary>Carpeta donde se guardan los archivos de log.</summary>
    public string LogDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MiniMarketPro", "Logs");

    public void Info(string action, string message) => Write(MiniMarketPro.Models.LogLevel.Info, action, message, null);

    public void Warning(string action, string message) => Write(MiniMarketPro.Models.LogLevel.Warning, action, message, null);

    public void Error(string action, string message, Exception? exception = null)
        => Write(MiniMarketPro.Models.LogLevel.Error, action, message, exception);

    private void Write(LogLevel level, string action, string message, Exception? exception)
    {
        try
        {
            var timestamp = DateTime.Now;
            var user = _session.UsernameOrNull;

            // 1) Archivo de log diario
            Directory.CreateDirectory(LogDirectory);
            var file = Path.Combine(LogDirectory, $"log-{timestamp:yyyyMMdd}.txt");
            var line = $"{timestamp:yyyy-MM-dd HH:mm:ss} [{level}] ({user ?? "sistema"}) {action}: {message}";
            if (exception is not null)
                line += Environment.NewLine + "    " + exception;

            File.AppendAllText(file, line + Environment.NewLine);

            // 2) Base de datos (para consulta desde la app)
            _repository.AddAsync(new Models.AuditLog
            {
                Timestamp = timestamp,
                Level = level,
                User = user,
                Action = action,
                Message = message.Length > 500 ? message[..500] : message,
                Exception = exception?.ToString() is { Length: > 0 } ex && ex.Length > 2000 ? ex[..2000] : exception?.ToString()
            }).GetAwaiter().GetResult();
        }
        catch
        {
            // El log nunca debe romper la aplicación; se ignora cualquier fallo de escritura.
        }
    }

    public async Task<IReadOnlyList<Models.AuditLog>> GetRecentAsync(int count = 200, CancellationToken ct = default)
        => await _repository.GetRecentAsync(count, ct);

    /// <summary>Elimina registros de log con más de 90 días de antigüedad.</summary>
    public async Task CleanupAsync(CancellationToken ct = default)
    {
        try
        {
            await _repository.DeleteOlderThanAsync(DateTime.Now.AddDays(-90), ct);
        }
        catch
        {
            // Ignorar: limpieza de log no es crítica.
        }
    }
}
