using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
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

    /// <summary>Mutex nombrado que garantiza una sola instancia de MiniMarket Pro por usuario.</summary>
    private const string InstanceMutexName = @"Local\MiniMarketPro_SingleInstance";
    private static Mutex? _instanceMutex;

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    protected override void OnStartup(StartupEventArgs e)
    {
        // Antes de abrir cualquier ventana o tocar la BD, verificar que no haya otra instancia.
        if (!TryAcquireSingleInstance())
        {
            ActivateExistingInstance();
            MessageBox.Show(
                "MiniMarket Pro ya está abierto y funcionando.\n\n" +
                "Solo se permite una instancia a la vez. Utiliza la ventana que ya está abierta.",
                "MiniMarket Pro", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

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

    /// <summary>
    /// Intenta tomar el mutex de instancia única. Devuelve true solo si esta es la primera instancia.
    /// </summary>
    private static bool TryAcquireSingleInstance()
    {
        try
        {
            var mutex = new Mutex(true, InstanceMutexName, out var createdNew);
            if (!createdNew)
            {
                mutex.Dispose();
                return false;
            }
            _instanceMutex = mutex;
            return true;
        }
        catch (AbandonedMutexException)
        {
            // La instancia anterior cerró de forma abrupta: esta toma el control del mutex.
            var mutex = new Mutex(false, InstanceMutexName);
            mutex.WaitOne(0);
            _instanceMutex = mutex;
            return true;
        }
    }

    /// <summary>Trae al frente la ventana de la instancia que ya está ejecutándose.</summary>
    private static void ActivateExistingInstance()
    {
        try
        {
            var current = Process.GetCurrentProcess();
            var existing = Process.GetProcessesByName(current.ProcessName)
                .FirstOrDefault(p => p.Id != current.Id && p.MainWindowHandle != IntPtr.Zero);
            if (existing is null) return;

            ShowWindow(existing.MainWindowHandle, 9); // SW_RESTORE
            SetForegroundWindow(existing.MainWindowHandle);
        }
        catch
        {
            // Best effort: el mensaje se muestra de todos modos.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            if (_instanceMutex is not null)
            {
                _instanceMutex.ReleaseMutex();
                _instanceMutex.Dispose();
                _instanceMutex = null;
            }
        }
        catch (ApplicationException)
        {
            // El mutex ya fue liberado o no pertenece a esta instancia.
        }
        base.OnExit(e);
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