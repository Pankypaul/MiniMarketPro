using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Ventana principal de la aplicación (shell con navegación MVVM).
/// Incluye un ViewLocator explícito: mapea cada ViewModel con su vista.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    /// <summary>Mapa explícito ViewModel -> Vista (único punto de verdad de la navegación visual).</summary>
    private static readonly Dictionary<Type, Type> ViewMap = new()
    {
        [typeof(DashboardViewModel)] = typeof(DashboardView),
        [typeof(SalesViewModel)] = typeof(SalesView),
        [typeof(LowStockViewModel)] = typeof(LowStockView),
        [typeof(CashViewModel)] = typeof(CashView),
        [typeof(ProductsViewModel)] = typeof(ProductsView),
        [typeof(CustomersViewModel)] = typeof(CustomersView),
        [typeof(SuppliersViewModel)] = typeof(SuppliersView),
        [typeof(PurchasesViewModel)] = typeof(PurchasesView),
        [typeof(HistoryViewModel)] = typeof(HistoryView),
        [typeof(ReportsViewModel)] = typeof(ReportsView),
        [typeof(UsersViewModel)] = typeof(UsersView),
        [typeof(SettingsViewModel)] = typeof(SettingsView),
    };

    public MainWindow()
        : this(App.ServiceProvider!)
    {
    }

    public MainWindow(IServiceProvider provider)
    {
        InitializeComponent();

        _viewModel = provider.GetRequiredService<MainViewModel>();
        DataContext = _viewModel;

        // Navegación: cada vez que cambia el ViewModel actual se muestra su vista.
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        Loaded += (_, _) =>
        {
            _viewModel.Initialize();
            _viewModel.LoadedCommand.Execute(null);

            // Muestra la vista inicial por si el cambio se produjo antes de suscribirse.
            ShowView(_viewModel.CurrentView);

            // Aplica el tamaño de interfaz guardado.
            var uiPrefs = App.ServiceProvider?.GetService<IUiPreferencesService>();
            if (uiPrefs != null)
                uiPrefs.ApplyScale(uiPrefs.Current.UiScalePercent);
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentView))
            ShowView(_viewModel.CurrentView);
    }

    /// <summary>
    /// Crea la vista correspondiente al ViewModel y la muestra en el área de contenido.
    /// </summary>
    private void ShowView(object? viewModel)
    {
        if (viewModel is null)
        {
            ContentHost.Content = null;
            return;
        }

        if (!ViewMap.TryGetValue(viewModel.GetType(), out var viewType))
        {
            ContentHost.Content = new TextBlock
            {
                Text = $"No se encontró la vista para {viewModel.GetType().Name}.",
                Foreground = (System.Windows.Media.Brush)FindResource("DangerBrush"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            return;
        }

        var view = (UserControl)Activator.CreateInstance(viewType)!;
        view.DataContext = viewModel;

        ContentHost.Content = view;
    }

    // ==================== Arrastre de la ventana ====================

    /// <summary>
    /// Permite mover la ventana arrastrando desde la barra superior o el menú lateral
    /// (la ventana no tiene barra de título estándar).
    /// Los botones y controles excluyen el arrastre porque marcan el evento como manejado.
    /// </summary>
    private void OnDragAreaMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled) return;            // clic sobre un botón/control: no arrastrar

        // Nunca iniciar arrastre desde el menú lateral ni desde botones:
        // el arrastre interceptaba el clic y podía mover o maximizar la ventana.
        if (e.OriginalSource is DependencyObject origin &&
            (FindVisualAncestor<ListBoxItem>(origin) is not null ||
             FindVisualAncestor<Button>(origin) is not null))
            return;

        // Doble clic en la barra superior: maximizar / restaurar
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // Puede ocurrir si el botón ya se soltó: se ignora.
        }
    }

    // ==================== Botones de ventana personalizados ====================

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("¿Cerrar MiniMarket Pro?", "Salir",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            Application.Current.Shutdown();
        }
    }

    /// <summary>
    /// Permite mover la ventana con el Mouse desde la barra superior y el menú lateral
    /// (ver OnDragAreaMouseDown). El override general se eliminó: interfería con los controles.
    /// </summary>

    // Atajos de teclado globales
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        // Ctrl + N: enfocar búsqueda de productos en el punto de venta
        if (e.KeyboardDevice.Modifiers == ModifierKeys.Control && e.Key == Key.N)
        {
            if (FindVisualChild<System.Windows.Controls.TextBox>(this, tb => tb.Name == "SearchTextBox") is { } box)
            {
                box.Focus();
                e.Handled = true;
            }
        }
    }

    private static T? FindVisualAncestor<T>(DependencyObject element) where T : DependencyObject
    {
        var current = VisualTreeHelper.GetParent(element);
        while (current is not null)
        {
            if (current is T match) return match;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private static T? FindVisualChild<T>(DependencyObject parent, Func<T, bool> predicate)
        where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);

            if (child is T typed && predicate(typed))
                return typed;

            var found = FindVisualChild(child, predicate);
            if (found is not null)
                return found;
        }

        return null;
    }
}