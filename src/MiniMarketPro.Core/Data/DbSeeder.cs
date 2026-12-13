using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data;

/// <summary>
/// Datos iniciales del sistema: usuarios, configuración, categorías y productos de ejemplo.
/// Se ejecuta una sola vez la primera vez que abre la aplicación.
/// </summary>
public static class DbSeeder
{
    // Contraseñas iniciales (se recomienda cambiarlas después del primer ingreso)
    public const string AdminUsername = "admin";
    public const string DefaultAdminPassword = "Admin.2026";
    public const string CashierUsername = "cajero";
    public const string DefaultCashierPassword = "Cajero.2026";

    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        // ---------- Configuración del negocio (registro único) ----------
        if (!await db.BusinessSettings.AnyAsync(ct))
        {
            db.BusinessSettings.Add(new BusinessSettings { Id = BusinessSettings.SingletonId });
        }

        // ---------- Usuarios ----------
        if (!await db.Users.AnyAsync(ct))
        {
            var (adminHash, adminSalt) = PasswordHasher.Hash(DefaultAdminPassword);
            var (cashierHash, cashierSalt) = PasswordHasher.Hash(DefaultCashierPassword);

            db.Users.AddRange(
                new User
                {
                    Username = AdminUsername,
                    FullName = "Administrador del sistema",
                    PasswordHash = adminHash,
                    PasswordSalt = adminSalt,
                    Role = UserRole.Administrator,
                    IsActive = true
                },
                new User
                {
                    Username = CashierUsername,
                    FullName = "Cajero(a) del local",
                    PasswordHash = cashierHash,
                    PasswordSalt = cashierSalt,
                    Role = UserRole.Cashier,
                    IsActive = true
                });
        }

        // ---------- Categorías ----------
        if (!await db.Categories.AnyAsync(ct))
        {
            db.Categories.AddRange(
                new Category { Name = "Bebidas", Description = "Bebidas y líquidos" },
                new Category { Name = "Abarrotes", Description = "Productos de almacén" },
                new Category { Name = "Lácteos", Description = "Leches, yogures y quesos" },
                new Category { Name = "Panadería", Description = "Pan y masas" },
                new Category { Name = "Aseo", Description = "Productos de limpieza" },
                new Category { Name = "Snacks", Description = "Galletas, dulces y snacks" });
        }

        await db.SaveChangesAsync(ct);

        // ---------- Productos de ejemplo ----------
        if (!await db.Products.AnyAsync(ct))
        {
            var bebidas = await db.Categories.FirstAsync(c => c.Name == "Bebidas", ct);
            var abarrotes = await db.Categories.FirstAsync(c => c.Name == "Abarrotes", ct);
            var lacteos = await db.Categories.FirstAsync(c => c.Name == "Lácteos", ct);
            var panaderia = await db.Categories.FirstAsync(c => c.Name == "Panadería", ct);
            var aseo = await db.Categories.FirstAsync(c => c.Name == "Aseo", ct);
            var snacks = await db.Categories.FirstAsync(c => c.Name == "Snacks", ct);

            db.Products.AddRange(
                new Product { Code = "BEB-001", Barcode = "7800000000016", Name = "Bebida Coca-Cola 1,5 L", CategoryId = bebidas.Id, Brand = "Coca-Cola", PurchasePrice = 1200, SalePrice = 1800, Stock = 24, MinStock = 6, TaxRate = 19 },
                new Product { Code = "BEB-002", Barcode = "7800000000023", Name = "Bebida Fanta 1,5 L", CategoryId = bebidas.Id, Brand = "Fanta", PurchasePrice = 1100, SalePrice = 1750, Stock = 18, MinStock = 6, TaxRate = 19 },
                new Product { Code = "BEB-003", Barcode = "7800000000030", Name = "Agua Mineral 2 L sin gas", CategoryId = bebidas.Id, Brand = "Vital", PurchasePrice = 700, SalePrice = 1200, Stock = 30, MinStock = 10, TaxRate = 19 },
                new Product { Code = "ABA-001", Barcode = "7800000000047", Name = "Arroz Grado 1 1 kg", CategoryId = abarrotes.Id, Brand = "Tucapel", PurchasePrice = 950, SalePrice = 1400, Stock = 40, MinStock = 10, TaxRate = 0 },
                new Product { Code = "ABA-002", Barcode = "7800000000054", Name = "Aceite Maravilla 900 ml", CategoryId = abarrotes.Id, Brand = "Maravilla", PurchasePrice = 1600, SalePrice = 2300, Stock = 20, MinStock = 5, TaxRate = 0 },
                new Product { Code = "ABA-003", Barcode = "7800000000061", Name = "Azúcar Iansa 1 kg", CategoryId = abarrotes.Id, Brand = "Iansa", PurchasePrice = 850, SalePrice = 1250, Stock = 25, MinStock = 8, TaxRate = 0 },
                new Product { Code = "LAC-001", Barcode = "7800000000078", Name = "Leche Colun Entera 1 L", CategoryId = lacteos.Id, Brand = "Colun", PurchasePrice = 800, SalePrice = 1150, Stock = 36, MinStock = 12, TaxRate = 19 },
                new Product { Code = "LAC-002", Barcode = "7800000000085", Name = "Yoghur Colun Vainilla 125 g", CategoryId = lacteos.Id, Brand = "Colun", PurchasePrice = 350, SalePrice = 620, Stock = 30, MinStock = 10, TaxRate = 19 },
                new Product { Code = "PAN-001", Barcode = "7800000000092", Name = "Pan Hallulla unidad", CategoryId = panaderia.Id, Brand = "Artisan", PurchasePrice = 180, SalePrice = 350, Stock = 5, MinStock = 10, TaxRate = 0 },
                new Product { Code = "PAN-002", Barcode = "7800000000108", Name = "Pan Marraqueta unidad", CategoryId = panaderia.Id, Brand = "Artisan", PurchasePrice = 180, SalePrice = 350, Stock = 3, MinStock = 10, TaxRate = 0 },
                new Product { Code = "ASE-001", Barcode = "7800000000115", Name = "Detergente Oso 1 kg", CategoryId = aseo.Id, Brand = "Oso", PurchasePrice = 1450, SalePrice = 2100, Stock = 12, MinStock = 4, TaxRate = 19 },
                new Product { Code = "ASE-002", Barcode = "7800000000122", Name = "Cloro Gel 1 L", CategoryId = aseo.Id, Brand = "Clorowite", PurchasePrice = 750, SalePrice = 1250, Stock = 15, MinStock = 5, TaxRate = 19 },
                new Product { Code = "SNK-001", Barcode = "7800000000139", Name = "Galletas Oreo 118 g", CategoryId = snacks.Id, Brand = "Oreo", PurchasePrice = 550, SalePrice = 900, Stock = 20, MinStock = 6, TaxRate = 19 },
                new Product { Code = "SNK-002", Barcode = "7800000000146", Name = "Papas Fritas Lays 150 g", CategoryId = snacks.Id, Brand = "Lays", PurchasePrice = 780, SalePrice = 1250, Stock = 14, MinStock = 5, TaxRate = 19 });
            await db.SaveChangesAsync(ct);
        }
    }
}