using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de la configuración del negocio (registro único).
/// </summary>
public interface ISettingsRepository : IRepository<BusinessSettings>
{
    Task<BusinessSettings> GetAsync(CancellationToken ct = default);
}

public class SettingsRepository : Repository<BusinessSettings>, ISettingsRepository
{
    public SettingsRepository(AppDbContext db) : base(db) { }

    /// <summary>
    /// Obtiene la configuración del negocio (si no existe, la crea con valores por defecto).
    /// </summary>
    public async Task<BusinessSettings> GetAsync(CancellationToken ct = default)
    {
        var settings = await Set.FirstOrDefaultAsync(s => s.Id == BusinessSettings.SingletonId, ct);
        if (settings is null)
        {
            settings = new BusinessSettings { Id = BusinessSettings.SingletonId };
            await AddAsync(settings, ct);
        }
        return settings;
    }
}

/// <summary>
/// Repositorio del log de auditoría (registro de errores y eventos).
/// </summary>
public interface IAuditLogRepository : IRepository<AuditLog>
{
    Task<IReadOnlyList<AuditLog>> GetRecentAsync(int count, CancellationToken ct = default);
    Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct = default);
}

public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(int count, CancellationToken ct = default)
        => await Set.AsNoTracking().OrderByDescending(l => l.Timestamp).Take(count).ToListAsync(ct);

    public async Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        var old = await Set.Where(l => l.Timestamp < cutoff).ToListAsync(ct);
        if (old.Count == 0) return 0;

        Set.RemoveRange(old);
        return await SaveChangesAsync(ct);
    }
}