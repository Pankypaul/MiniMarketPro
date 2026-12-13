using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data;

/// <summary>
/// Contexto principal de Entity Framework Core (SQLite).
/// Gestiona todas las entidades del sistema y sus relaciones normalizadas.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // ==================== DbSets ====================
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();
    public DbSet<CashMovement> CashMovements => Set<CashMovement>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();
    public DbSet<BusinessSettings> BusinessSettings => Set<BusinessSettings>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas las configuraciones (IEntityTypeConfiguration) del ensamblado.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Precisión global para propiedades decimales (evita warnings de SQLite).
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                {
                    property.SetColumnType("TEXT");
                    property.SetPrecision(18);
                    property.SetScale(2);
                }
            }
        }
    }

    /// <summary>
    /// Genera el siguiente número correlativo para ventas: V-000001, V-000002...
    /// </summary>
    public async Task<string> GetNextSaleNumberAsync(CancellationToken ct = default)
        => await GetNextNumberAsync("V-", Sales.Select(s => s.Number), ct);

    /// <summary>
    /// Genera el siguiente número correlativo para compras: C-000001, C-000002...
    /// </summary>
    public async Task<string> GetNextPurchaseNumberAsync(CancellationToken ct = default)
        => await GetNextNumberAsync("C-", Purchases.Select(p => p.Number), ct);

    private static async Task<string> GetNextNumberAsync(
        string prefix, IQueryable<string> existing, CancellationToken ct)
    {
        var last = await existing
            .Where(n => n.StartsWith(prefix))
            .OrderByDescending(n => n)
            .FirstOrDefaultAsync(ct);

        var nextValue = 1;
        if (!string.IsNullOrWhiteSpace(last) && int.TryParse(last[prefix.Length..], out var parsed))
        {
            nextValue = parsed + 1;
        }

        return $"{prefix}{nextValue:000000}";
    }
}