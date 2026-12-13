using System.IO;

namespace MiniMarketPro.Data;

/// <summary>
/// Configuración de la base de datos SQLite (ruta del archivo y cadena de conexión).
/// La base se guarda en: %LOCALAPPDATA%\MiniMarketPro\minimarketpro.db
/// </summary>
public static class DatabaseConfig
{
    public const string DatabaseFileName = "minimarketpro.db";

    /// <summary>Carpeta donde se almacena la base de datos del usuario.</summary>
    public static string DataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MiniMarketPro");

    /// <summary>Ruta completa del archivo de base de datos.</summary>
    public static string DatabasePath => Path.Combine(DataFolder, DatabaseFileName);

    /// <summary>Cadena de conexión de SQLite.</summary>
    public static string ConnectionString => $"Data Source={DatabasePath}";

    /// <summary>
    /// Crea la carpeta de datos si no existe (llamar antes de usar la conexión).
    /// </summary>
    public static void EnsureDataFolder() => Directory.CreateDirectory(DataFolder);
}