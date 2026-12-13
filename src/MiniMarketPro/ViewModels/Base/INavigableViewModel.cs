using MiniMarketPro.Models;

namespace MiniMarketPro.ViewModels.Base;

/// <summary>
/// Interfaz para ViewModels que deben refrescar sus datos al ser navegados.
/// </summary>
public interface INavigableViewModel
{
    void OnNavigatedTo();
}

/// <summary>
/// Elemento del menú lateral de navegación.
/// </summary>
public sealed class NavItem
{
    public required string Title { get; init; }
    public required string Glyph { get; init; }
    public required Type ViewModelType { get; init; }

    /// <summary>Roles con acceso a la sección (vacío = todos los roles autenticados).</summary>
    public UserRole[] AllowedRoles { get; init; } = Array.Empty<UserRole>();
}