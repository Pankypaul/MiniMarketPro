using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Data;
using MiniMarketPro.Repositories;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Services;

/// <summary>
/// Registro central de dependencias (contenedor DI) de la aplicación.
/// Principio de inversión de dependencias (SOLID): las vistas y ViewModels
/// solo dependen de interfaces.
/// </summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddMiniMarketPro(this IServiceCollection services)
    {
        // ==================== Capa de datos ====================
        DatabaseConfig.EnsureDataFolder();

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(DatabaseConfig.ConnectionString),
            ServiceLifetime.Singleton, ServiceLifetime.Singleton);

        // ==================== Repositorios ====================
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IProductRepository, ProductRepository>();
        services.AddSingleton<ISaleRepository, SaleRepository>();
        services.AddSingleton<ICashRegisterRepository, CashRegisterRepository>();
        services.AddSingleton<ICustomerRepository, CustomerRepository>();
        services.AddSingleton<ISupplierRepository, SupplierRepository>();
        services.AddSingleton<IPurchaseRepository, PurchaseRepository>();
        services.AddSingleton<ISettingsRepository, SettingsRepository>();
        services.AddSingleton<IAuditLogRepository, AuditLogRepository>();

        // ==================== Servicios ====================
        services.AddSingleton<ISessionShim, SessionContextShim>();
        services.AddSingleton<ILogService, LogService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IUiPreferencesService, UiPreferencesService>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IProductService, ProductService>();
        services.AddSingleton<ISalesService, SalesService>();
        services.AddSingleton<ICashRegisterService, CashRegisterService>();
        services.AddSingleton<IReportService, ReportService>();
        services.AddSingleton<ICustomerService, CustomerService>();
        services.AddSingleton<ISupplierService, SupplierService>();
        services.AddSingleton<IPurchaseService, PurchaseService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IBackupService, BackupService>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<IExcelService, ExcelService>();
        services.AddSingleton<IPdfService, PdfService>();
        services.AddSingleton<IAlertService, AlertService>();
        services.AddSingleton<INavigationService>(provider =>
            new NavigationService(provider));

        // ==================== ViewModels ====================
        services.AddTransient<LoginViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<ProductsViewModel>();
        // El punto de venta es singleton: conserva el carrito al cambiar de pantalla.
        services.AddSingleton<SalesViewModel>();
        services.AddTransient<CashViewModel>();
        services.AddTransient<HistoryViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<CustomersViewModel>();
        services.AddTransient<SuppliersViewModel>();
        services.AddTransient<PurchasesViewModel>();
        services.AddTransient<UsersViewModel>();
        services.AddTransient<LowStockViewModel>();
        services.AddTransient<SettingsViewModel>();

        return services;
    }
}