using MiniMarketPro.Models;

namespace MiniMarketPro.Helpers;

/// <summary>
/// Contexto de la sesión activa: usuario actual y sus permisos derivados del rol.
/// </summary>
public sealed class SessionContext
{
    private static readonly SessionContext InstanceValue = new();
    public static SessionContext Instance => InstanceValue;

    private SessionContext() { }

    /// <summary>Usuario que ha iniciado sesión (null si no hay sesión).</summary>
    public User? CurrentUser { get; private set; }

    /// <summary>Indica si hay una sesión activa.</summary>
    public bool IsAuthenticated => CurrentUser is not null;

    /// <summary>Indica si el usuario actual es administrador.</summary>
    public bool IsAdministrator => CurrentUser?.Role == UserRole.Administrator;

    // ==================== Permisos por rol ====================
    /// <summary>Puede operar el punto de venta (vender).</summary>
    public bool CanSell => IsAuthenticated;

    /// <summary>Puede administrar el inventario completo (crear/editar/eliminar productos).</summary>
    public bool CanManageInventory => IsAdministrator;

    /// <summary>Puede eliminar productos (solo administrador).</summary>
    public bool CanDeleteProducts => IsAdministrator;

    /// <summary>Puede ver reportes y el dashboard (solo administrador).</summary>
    public bool CanViewReports => IsAdministrator;

    /// <summary>Puede modificar la configuración del negocio (solo administrador).</summary>
    public bool CanConfigure => IsAdministrator;

    /// <summary>Puede administrar compras a proveedores (solo administrador).</summary>
    public bool CanManagePurchases => IsAdministrator;

    /// <summary>Inicia la sesión con el usuario especificado.</summary>
    public void SignIn(User user)
    {
        CurrentUser = user;
        user.LastLoginAt = DateTime.Now;
    }

    /// <summary>Cierra la sesión actual.</summary>
    public void SignOut() => CurrentUser = null;

    /// <summary>Nombre del usuario actual (para mostrar en la interfaz).</summary>
    public string DisplayName => CurrentUser?.FullName ?? "Invitado";

    /// <summary>Rol del usuario actual (para mostrar en la interfaz).</summary>
    public string RoleName => CurrentUser?.RoleName ?? "—";
}