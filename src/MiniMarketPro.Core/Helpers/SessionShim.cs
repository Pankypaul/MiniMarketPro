namespace MiniMarketPro.Services;

/// <summary>
/// Abstracción mínima del contexto de sesión para el servicio de log.
/// </summary>
public interface ISessionShim
{
    string? UsernameOrNull { get; }
}

/// <summary>
/// Pequeño adaptador para evitar acoplar el servicio de log al contexto estático.
/// (Permite sustituirlo fácilmente en pruebas unitarias.)
/// </summary>
public class SessionContextShim : ISessionShim
{
    public string? UsernameOrNull =>
        Helpers.SessionContext.Instance.IsAuthenticated
            ? Helpers.SessionContext.Instance.CurrentUser!.Username
            : null;
}