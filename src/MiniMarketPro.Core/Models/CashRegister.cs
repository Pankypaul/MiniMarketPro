using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketPro.Models;

/// <summary>
/// Sesión de caja (apertura / cierre).
/// </summary>
public class CashRegister
{
    public int Id { get; set; }

    /// <summary>Fecha y hora de apertura de caja.</summary>
    public DateTime OpenedAt { get; set; } = DateTime.Now;

    public int? OpenedByUserId { get; set; }

    /// <summary>Usuario que abrió la caja.</summary>
    public User? OpenedByUser { get; set; }

    /// <summary>Fecha y hora de cierre de caja (null si está abierta).</summary>
    public DateTime? ClosedAt { get; set; }

    public int? ClosedByUserId { get; set; }

    /// <summary>Usuario que cerró la caja.</summary>
    public User? ClosedByUser { get; set; }

    /// <summary>Monto con el que se abrió la caja.</summary>
    public decimal OpeningAmount { get; set; }

    /// <summary>Monto contado al cerrar (null si está abierta).</summary>
    public decimal? ClosingAmount { get; set; }

    /// <summary>Estado actual de la caja.</summary>
    public CashRegisterStatus Status { get; set; } = CashRegisterStatus.Open;

    [MaxLength(300)]
    public string Notes { get; set; } = string.Empty;

    /// <summary>Movimientos (ingresos / retiros) registrados durante la sesión.</summary>
    public ICollection<CashMovement> Movements { get; set; } = new List<CashMovement>();

    [NotMapped]
    public string StatusName => Status == CashRegisterStatus.Open ? "Abierta" : "Cerrada";

    [NotMapped]
    public string OpenedByName => OpenedByUser?.FullName ?? "—";
}

/// <summary>
/// Movimiento manual de caja (ingreso o retiro de dinero).
/// </summary>
public class CashMovement
{
    public int Id { get; set; }

    public int CashRegisterId { get; set; }

    /// <summary>Sesión de caja a la que pertenece el movimiento.</summary>
    public CashRegister? CashRegister { get; set; }

    /// <summary>Tipo de movimiento (ingreso o retiro).</summary>
    public CashMovementType Type { get; set; }

    /// <summary>Monto del movimiento.</summary>
    public decimal Amount { get; set; }

    /// <summary>Motivo del movimiento.</summary>
    [MaxLength(250)]
    public string Reason { get; set; } = string.Empty;

    public int? UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [NotMapped]
    public string TypeName => Type == CashMovementType.Income ? "Ingreso" : "Retiro";
}