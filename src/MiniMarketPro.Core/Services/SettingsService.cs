using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de configuración del negocio (registro único).
/// </summary>
public interface ISettingsService
{
    Task<BusinessSettings> GetAsync(CancellationToken ct = default);
    Task SaveAsync(BusinessSettings settings, CancellationToken ct = default);
}

public class SettingsService : ISettingsService
{
    private readonly ISettingsRepository _repo;

    public SettingsService(ISettingsRepository repo) => _repo = repo;

    public async Task<BusinessSettings> GetAsync(CancellationToken ct = default)
        => await _repo.GetAsync(ct);

    public async Task SaveAsync(BusinessSettings settings, CancellationToken ct = default)
    {
        _repo.Update(settings);
        await _repo.SaveChangesAsync(ct);
    }
}