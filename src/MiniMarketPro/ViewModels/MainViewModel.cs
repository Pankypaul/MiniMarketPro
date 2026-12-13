using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de la ventana principal (shell): navegación, cabecera y alertas.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;
    private readonly ISettingsService _settings;
    private readonly IAlertService _alerts;
    private readonly IThemeService _theme;
    private readonly ILogService _log;
    private readonly IDialogService _dialogs;
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    public MainViewModel(
        INavigationService navigation,
        IAuthService auth,
        ISettingsService settings,
        IAlertService alerts,
        IThemeService theme,
        ILogService log,
        IDialogService dialogs)
    {
        _navigation = navigation;
        _auth = auth;
        _settings = settings;
        _alerts = alerts;
        _theme = theme;
        _log = log;
        _dialogs = dialogs;

        BuildMenu();
        CurrentTime = DateTime.Now;

        _clockTimer.Tick += (_, _) => CurrentTime = DateTime.Now;
        _clockTimer.Start();
    }

    // ==================== Cabecera ====================

    [ObservableProperty]
    private string _businessName = "MiniMarket Pro";

    [ObservableProperty]
    private string _userDisplay = string.Empty;

    [ObservableProperty]
    private string _userRole = string.Empty;

    [ObservableProperty]
    private DateTime _currentTime;

    [ObservableProperty]
    private int _alertCount;

    [ObservableProperty]
    private bool _isDarkTheme;

    // ==================== Navegación ====================

    public ObservableCollection<NavItem> MenuItems { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentView))]
    private NavItem? _selectedNavItem;

    [ObservableProperty]
    private object? _currentView;

    public INavigationService Navigation => _navigation;

    /// <summary>
    /// Construye el menú lateral según los permisos del usuario autenticado.
    /// </summary>
    private void BuildMenu()
    {
        var user = SessionContext.Instance.CurrentUser;
        var isAdmin = user?.IsAdministrator ?? false;

        MenuItems.Clear();

        if (isAdmin)
        {
            MenuItems.Add(new NavItem { Title = "Dashboard", Glyph = "\uE80F", ViewModelType = typeof(DashboardViewModel) });
        }

        MenuItems.Add(new NavItem { Title = "Vender", Glyph = "\uE7BF", ViewModelType = typeof(SalesViewModel) });
        MenuItems.Add(new NavItem { Title = "Caja", Glyph = "\uE825", ViewModelType = typeof(CashViewModel) });

        if (isAdmin)
        {
            MenuItems.Add(new NavItem { Title = "Inventario", Glyph = "\uE8B7", ViewModelType = typeof(ProductsViewModel) });
            MenuItems.Add(new NavItem { Title = "Clientes", Glyph = "\uE77B", ViewModelType = typeof(CustomersViewModel) });
            MenuItems.Add(new NavItem { Title = "Proveedores", Glyph = "\uE8A5", ViewModelType = typeof(SuppliersViewModel) });
            MenuItems.Add(new NavItem { Title = "Compras", Glyph = "\uE8B3", ViewModelType = typeof(PurchasesViewModel) });
            MenuItems.Add(new NavItem { Title = "Historial", Glyph = "\uE81C", ViewModelType = typeof(HistoryViewModel) });
            MenuItems.Add(new NavItem { Title = "Reportes", Glyph = "\uE9D2", ViewModelType = typeof(ReportsViewModel) });
            MenuItems.Add(new NavItem { Title = "Usuarios", Glyph = "\uE77B", ViewModelType = typeof(UsersViewModel) });
            MenuItems.Add(new NavItem { Title = "Configuración", Glyph = "\uE713", ViewModelType = typeof(SettingsViewModel) });
        }
    }

    partial void OnSelectedNavItemChanged(NavItem? value)
    {
        if (value is null) return;
        NavigateToItem(value);
    }

    private void NavigateToItem(NavItem item)
    {
        // El NavigationService resuelve la instancia desde DI y ejecuta OnNavigatedTo().
        _navigation.NavigateTo(item.ViewModelType);

        CurrentView = _navigation.CurrentViewModel;
    }

    /// <summary>Navega a la vista inicial después del login.</summary>
    public void Initialize()
    {
        var user = SessionContext.Instance.CurrentUser;
        UserDisplay = user?.FullName ?? "—";
        UserRole = user?.RoleName ?? "—";

        var settings = _settings.GetAsync().GetAwaiter().GetResult();
        BusinessName = settings.BusinessName;
        IsDarkTheme = settings.Theme == ThemeMode.Dark;

        // Refrescar alertas periódicamente (cada 30 segundos)
        var alertTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        alertTimer.Tick += async (_, _) => await RefreshAlertsAsync();
        alertTimer.Start();

        // Navegar a la primera sección disponible
        var first = MenuItems.FirstOrDefault(m => m.ViewModelType == typeof(DashboardViewModel))
                    ?? MenuItems[0];

        SelectedNavItem = first;
    }

    private async Task RefreshAlertsAsync()
    {
        try
        {
            var alerts = await _alerts.GetAlertsAsync();
            AlertCount = alerts.Count;
        }
        catch
        {
            // Ignorar errores al refrescar alertas
        }
    }

    [RelayCommand]
    private async Task LoadedAsync()
    {
        await RefreshAlertsAsync();
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _theme.Toggle();
        IsDarkTheme = _theme.Current == ThemeMode.Dark;

        // Persistir la preferencia del usuario
        var settings = _settings.GetAsync().GetAwaiter().GetResult();
        settings.Theme = _theme.Current;
        _ = _settings.SaveAsync(settings);
    }

    [RelayCommand]
    private void ShowAlerts()
    {
        var alerts = _alerts.GetAlertsAsync().GetAwaiter().GetResult();
        if (alerts.Count == 0)
        {
            _dialogs.ShowInfo("No hay alertas de inventario. ¡Todo en orden!", "Alertas");
            return;
        }

        var message = string.Join("\n", alerts.Take(10).Select(a => "• " + a.Message));
        if (alerts.Count > 10)
            message += $"\n… y {alerts.Count - 10} alertas más.";

        _dialogs.ShowWarning(message, $"Alertas de inventario ({alerts.Count})");
    }

    [RelayCommand]
    private void SignOut()
    {
        if (!_dialogs.Confirm("¿Cerrar la sesión actual?", "Cerrar sesión")) return;

        _log.Info("Sesión", $"Usuario '{SessionContext.Instance.CurrentUser?.Username}' cerró sesión.");
        SessionContext.Instance.SignOut();

        foreach (Window window in Application.Current.Windows.Cast<Window>().ToList())
        {
            if (window is not Views.LoginWindow)
                window.Close();
        }

        ShowLoginWindow();
    }

    private static void ShowLoginWindow()
    {
        var login = new Views.LoginWindow(App.ServiceProvider!);
        login.Show();
    }
}