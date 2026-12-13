using System.ComponentModel.DataAnnotations;

namespace MiniMarketPro.Models;

/// <summary>
/// Cliente del negocio (opcional para ventas mostrador).
/// </summary>
public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>RUT chileno del cliente (formato 12.345.678-9).</summary>
    [MaxLength(12)]
    public string? Rut { get; set; }

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Notes { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Compras realizadas por el cliente.</summary>
    public ICollection<Sale> Sales { get; set; } = new List<Sale>();
}

/// <summary>
/// Proveedor de productos.
/// </summary>
public class Supplier
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Empresa o razón social del proveedor.</summary>
    [MaxLength(150)]
    public string Company { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Notes { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Compras realizadas a este proveedor.</summary>
    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}