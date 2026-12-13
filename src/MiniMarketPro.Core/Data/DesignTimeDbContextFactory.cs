using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MiniMarketPro.Data;

/// <summary>
/// Factoría de tiempo de diseño: permite ejecutar los comandos de
/// Entity Framework Core (migraciones, actualizaciones) sobre la librería Core,
/// incluso en entornos sin interfaz gráfica.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(DatabaseConfig.ConnectionString)
            .Options;

        return new AppDbContext(options);
    }
}