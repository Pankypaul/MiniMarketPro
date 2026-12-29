namespace MiniMarketPro.Models;

/// <summary>
/// Roles de usuario del sistema.
/// </summary>
public enum UserRole
{
    /// <summary>Administrador: acceso completo al sistema.</summary>
    Administrator = 0,

    /// <summary>Cajero: solo ventas y caja. No puede eliminar productos ni modificar configuración.</summary>
    Cashier = 1
}

/// <summary>Métodos de pago disponibles en el punto de venta.</summary>
public enum PaymentMethod
{
    /// <summary>Efectivo.</summary>
    Cash = 0,

    /// <summary>Tarjeta de débito (valor histórico; hoy se usa Card).</summary>
    DebitCard = 1,

    /// <summary>Tarjeta de crédito (valor histórico; hoy se usa Card).</summary>
    CreditCard = 2,

    /// <summary>Transferencia bancaria.</summary>
    Transfer = 3,

    /// <summary>Pago con código QR (valor histórico; ya no se ofrece).</summary>
    Qr = 4,

    /// <summary>Tarjeta (débito o crédito) en el punto de venta.</summary>
    Card = 5
}

/// <summary>Estado de una venta registrada.</summary>
public enum SaleStatus
{
    /// <summary>Venta completada (activa).</summary>
    Completed = 0,

    /// <summary>Venta anulada (el stock fue devuelto).</summary>
    Annulled = 1
}

/// <summary>Tipo de movimiento de caja.</summary>
public enum CashMovementType
{
    /// <summary>Ingreso de dinero a caja.</summary>
    Income = 0,

    /// <summary>Retiro de dinero desde caja.</summary>
    Withdrawal = 1
}

/// <summary>Estado de la sesión de caja.</summary>
public enum CashRegisterStatus
{
    /// <summary>Caja abierta.</summary>
    Open = 0,

    /// <summary>Caja cerrada.</summary>
    Closed = 1
}

/// <summary>Nivel de stock de un producto (calculado).</summary>
public enum StockLevel
{
    /// <summary>Stock saludable.</summary>
    Ok = 0,

    /// <summary>Stock bajo (por debajo del mínimo configurado).</summary>
    Low = 1,

    /// <summary>Sin stock.</summary>
    Out = 2
}

/// <summary>Nivel de severidad para el registro de errores (logs).</summary>
public enum LogLevel
{
    Info = 0,
    Warning = 1,
    Error = 2
}

/// <summary>Tema visual de la aplicación.</summary>
public enum ThemeMode
{
    Light = 0,
    Dark = 1
}