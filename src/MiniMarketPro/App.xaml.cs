using System.Windows;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Data;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro;

/// <summary>
/// Punto de entrada de la aplicación: configura el contenedor DI,
/// inicializa la base de datos, aplica el tema y muestra el inicio de sesión.
/// </summary>
public partial class App : Application
{
    /// <summary>Proveedor de servicios global (inyección de dependencias).</summary>
    public static ServiceProvider? ServiceProvider { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // 1) Contenedor de dependencias
        var services = new ServiceCollection();
        services.AddMiniMarketPro();
        ServiceProvider = services.BuildServiceProvider();

        // 2) Base de datos + datos iniciales
        try
        {
            using var scope = ServiceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var log = scope.ServiceProvider.GetRequiredService<ILogService>();

            db.Database.Migrate();
            DbSeeder.SeedAsync(db).GetAwaiter().GetResult();

            // Limpieza de log antiguo (una vez al iniciar)
            log.CleanupAsync().GetAwaiter().GetResult();

            // Respaldo automático si corresponde
            var backup = scope.ServiceProvider.GetRequiredService<IBackupService>();
            backup.RunAutoBackupIfNeededAsync().GetAwaiter().GetResult();

            // Aplicar tema guardado
            var settings = scope.ServiceProvider.GetRequiredService<ISettingsService>();
            var businessSettings = settings.GetAsync().GetAwaiter().GetResult();
            var theme = scope.ServiceProvider.GetRequiredService<IThemeService>();
            theme.Apply(businessSettings.Theme);

            // Aplicar tamaño de interfaz guardado
            var uiPrefs = scope.ServiceProvider.GetRequiredService<IUiPreferencesService>();
            uiPrefs.Load();
            var savedScale = uiPrefs.Current.UiScalePercent;
            Dispatcher.BeginInvoke(new Action(() => uiPrefs.ApplyScale(savedScale)));
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error al inicializar la base de datos:\n{ex.Message}\n\n" +
                "Verifica que tengas permisos de escritura en la carpeta de la aplicación.",
                "MiniMarket Pro", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var log = ServiceProvider?.GetService<ILogService>();
        log?.Error("Aplicación", "Excepción no controlada en el hilo de interfaz.", e.Exception);

        MessageBox.Show(
            $"Se produjo un error inesperado:\n{e.Exception.Message}\n\n" +
            "El evento quedó registrado en el log del sistema.",
            "MiniMarket Pro", MessageBoxButton.OK, MessageBoxImage.Warning);

        e.Handled = true; // Mantiene la aplicación abierta
    }
}