using System.ComponentModel.DataAnnotations;

namespace MiniMarketPro.Models;

/// <summary>
/// Categoría de productos (por ejemplo: Bebidas, Abarrotes, Lácteos).
/// </summary>
public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}