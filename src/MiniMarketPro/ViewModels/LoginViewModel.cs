using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Data;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de la ventana de inicio de sesión.
/// </summary>
public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _auth;
    private readonly ILogService _log;

    public LoginViewModel(IAuthService auth, ILogService log)
    {
        _auth = auth;
        _log = log;
    }

    /// <summary>Evento disparado cuando el inicio de sesión es exitoso.</summary>
    public event EventHandler<User>? LoginSucceeded;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [RelayCommand]
    private void FillDemoCashier()
    {
        Username = DbSeeder.CashierUsername;
        Password = DbSeeder.DefaultCashierPassword;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        HasError = false;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            HasError = true;
            ErrorMessage = "Ingresa tu usuario y contraseña.";
            return;
        }

        IsBusy = true;

        try
        {
            var user = await _auth.LoginAsync(Username, Password);
            if (user is null)
            {
                HasError = true;
                ErrorMessage = "Usuario o contraseña incorrectos, o el usuario está inactivo.";
                Password = string.Empty;
                return;
            }

            LoginSucceeded?.Invoke(this, user);
        }
        catch (Exception ex)
        {
            _log.Error("Login", "Excepción al iniciar sesión.", ex);
            HasError = true;
            ErrorMessage = $"Error inesperado: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => Environment.Exit(0);
}