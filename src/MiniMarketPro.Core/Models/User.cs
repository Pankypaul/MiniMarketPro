using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketPro.Models;

/// <summary>
/// Usuario del sistema (Administrador o Cajero).
/// </summary>
public class User
{
    public int Id { get; set; }

    /// <summary>Nombre de usuario único para iniciar sesión.</summary>
    [Required, MaxLength(60)]
    public string Username { get; set; } = string.Empty;

    /// <summary>Nombre completo del usuario.</summary>
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Hash PBKDF2 de la contraseña (nunca se guarda en texto plano).</summary>
    [Required, MaxLength(200)]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Salt utilizado para el hash de la contraseña.</summary>
    [Required, MaxLength(200)]
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>Rol del usuario dentro del sistema.</summary>
    public UserRole Role { get; set; } = UserRole.Cashier;

    /// <summary>Indica si el usuario puede iniciar sesión.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? LastLoginAt { get; set; }

    // Propiedades calculadas (no se persisten en la base de datos)
    [NotMapped]
    public string RoleName => Role == UserRole.Administrator ? "Administrador" : "Cajero";

    [NotMapped]
    public bool IsAdministrator => Role == UserRole.Administrator;
}