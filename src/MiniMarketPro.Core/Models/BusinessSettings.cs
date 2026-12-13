using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniMarketPro.Models;

/// <summary>
/// Configuración general del negocio (registro único, Id = 1).
/// </summary>
public class BusinessSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    /// <summary>Nombre del negocio impreso en los tickets y reportes.</summary>
    [MaxLength(150)]
    public string BusinessName { get; set; } = "Mi Minimarket";

    /// <summary>Ruta del logo del negocio.</summary>
    [MaxLength(300)]
    public string? LogoPath { get; set; }

    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    /// <summary>RUT del negocio.</summary>
    [MaxLength(12)]
    public string Rut { get; set; } = string.Empty;

    /// <summary>Símbolo de moneda utilizado (por defecto pesos chilenos).</summary>
    [MaxLength(5)]
    public string CurrencySymbol { get; set; } = "$";

    /// <summary>Cultura de formato (por defecto es-CL).</summary>
    [MaxLength(10)]
    public string Culture { get; set; } = "es-CL";

    /// <summary>Tasa de IVA por defecto para nuevos productos (19%).</summary>
    [Range(0, 100)]
    public decimal DefaultTaxRate { get; set; } = 19m;

    /// <summary>Mensaje al pie del ticket de venta.</summary>
    [MaxLength(200)]
    public string TicketFooter { get; set; } = "¡Gracias por su compra!";

    /// <summary>Tema visual actual.</summary>
    public ThemeMode Theme { get; set; } = ThemeMode.Light;

    /// <summary>Activa los respaldos automáticos de la base de datos.</summary>
    public bool AutoBackupEnabled { get; set; } = true;

    /// <summary>Cantidad de días entre respaldos automáticos.</summary>
    [Range(1, 30)]
    public int AutoBackupIntervalDays { get; set; } = 1;

    /// <summary>Activa las alertas de stock bajo.</summary>
    public bool LowStockAlertsEnabled { get; set; } = true;

    /// <summary>Nombre de la impresora de tickets (vacío = impresora predeterminada).</summary>
    [MaxLength(150)]
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>Carpeta donde se guardan los respaldos.</summary>
    [MaxLength(300)]
    public string BackupPath { get; set; } = string.Empty;

    // Props de presentación
    [NotMapped]
    public string ThemeName => Theme == ThemeMode.Dark ? "Oscuro" : "Claro";
}

/// <summary>
/// Registro de auditoría / log de errores del sistema.
/// </summary>
public class AuditLog
{
    public int Id { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.Now;

    public LogLevel Level { get; set; }

    /// <summary>Usuario relacionado con el evento (si aplica).</summary>
    [MaxLength(120)]
    public string? User { get; set; }

    /// <summary>Acción o módulo que origina el evento.</summary>
    [MaxLength(120)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Exception { get; set; }

    [NotMapped]
    public string LevelName => Level switch
    {
        LogLevel.Warning => "Advertencia",
        LogLevel.Error => "Error",
        _ => "Información"
    };
}