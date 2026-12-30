using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Data;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Ventana de inicio de sesión. Código de acompañamiento mínimo (patrón MVVM:
/// toda la lógica vive en LoginViewModel).
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public LoginWindow()
        : this(App.ServiceProvider!)
    {
    }

    public LoginWindow(IServiceProvider provider)
    {
        InitializeComponent();

        // La ventana crece según el tamaño de letra, pero nunca se sale de la pantalla.
        // Si el contenido excede la altura disponible, el ScrollViewer interno permite verlo todo.
        var workArea = SystemParameters.WorkArea;
        MaxHeight = Math.Max(360, workArea.Height - 40);
        MaxWidth = Math.Max(360, workArea.Width - 40);
        MinHeight = Math.Min(420, MaxHeight);

        _viewModel = provider.GetRequiredService<LoginViewModel>();
        DataContext = _viewModel;

        _viewModel.LoginSucceeded += OnLoginSucceeded;
        Loaded += (_, _) => UsernameBox?.Focus();
    }

    /// <summary>Referencia al cuadro de usuario (para foco inicial).</summary>
    private TextBox? UsernameBox => FindName("UsernameTextBox") as TextBox;

    /// <summary>
    /// Cuando el login es exitoso: abre la ventana principal y cierra el login.
    /// </summary>
    private void OnLoginSucceeded(object? sender, Models.User user)
    {
        var main = new MainWindow(provider: App.ServiceProvider!);
        main.Show();

        // WPF mantenía como MainWindow el login (ya cerrado): causa errores al
        // asignar Owner a los diálogos. Se corrige explícitamente aquí.
        Application.Current.MainWindow = main;

        Close();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("¿Salir de MiniMarket Pro?", "Salir",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            Application.Current.Shutdown();
        }
    }

    private void OnFillAdminClick(object sender, RoutedEventArgs e)
    {
        _viewModel.Username = DbSeeder.AdminUsername;
        _viewModel.Password = DbSeeder.DefaultAdminPassword;
    }

    /// <summary>
    /// Manejador clic en botón Ingresar - alternativa al teclado Enter.
    /// </summary>
    private void OnLoginClick(object sender, RoutedEventArgs e)
    {
        // Sincronizar username y password ANTAS de ejecutar login
        // Esto asegura que los valores se capturen mientras el control tiene foco
        if (UsernameTextBox != null)
            _viewModel.Username = UsernameTextBox.Text;

        if (PasswordBox != null)
            _viewModel.Password = PasswordBox.Password;

        // Pequeño delay para asegurar que los valores se hayan procesado
        // antes de ejecutar el comando
        if (_viewModel.LoginCommand.CanExecute(null))
            _viewModel.LoginCommand.Execute(null);
    }

    /// <summary>
    /// Permite iniciar sesión presionando Enter en usuario o contraseña.
    /// </summary>
    private void OnCredentialsKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        // Sincronizar username y password antes de ejecutar login
        if (UsernameTextBox != null)
            _viewModel.Username = UsernameTextBox.Text;

        if (PasswordBox != null)
            _viewModel.Password = PasswordBox.Password;

        if (_viewModel.LoginCommand.CanExecute(null))
            _viewModel.LoginCommand.Execute(null);
    }

    /// <summary>
    /// Permite mover la ventana de login arrastrando desde el fondo o la tarjeta.
    /// No interfiere con los campos ni los botones.
    /// </summary>
    private void OnBackgroundMouseDown(object sender, MouseButtonEventArgs e)
    {
        // No arrastrar cuando el clic viene de un control interactivo
        if (e.OriginalSource is System.Windows.Controls.TextBox
            or System.Windows.Controls.PasswordBox
            or System.Windows.Controls.Button)
            return;

        if (e.ClickCount == 2) return;

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // El botón ya se soltó: se ignora.
        }
    }
}