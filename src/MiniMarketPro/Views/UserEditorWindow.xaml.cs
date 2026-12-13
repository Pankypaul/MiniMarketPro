using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Editor de usuarios (solo administradores). Crea usuarios o actualiza sus datos.
/// </summary>
public partial class UserEditorWindow : Window
{
    private readonly IAuthService _auth;
    private User _user = new();
    private bool _isNew = true;

    public UserEditorWindow(IServiceProvider provider)
    {
        InitializeComponent();
        _auth = provider.GetRequiredService<IAuthService>();
    }

    public void LoadUser(User? user)
    {
        _isNew = user is null;
        _user = user ?? new User { Role = UserRole.Cashier, IsActive = true };
        Title = _isNew ? "Nuevo usuario" : "Editar usuario";

        UsernameBox.Text = _user.Username;
        FullNameBox.Text = _user.FullName;
        RoleCombo.SelectedIndex = _user.Role == UserRole.Administrator ? 0 : 1;
        ActiveCheck.IsChecked = _user.IsActive;

        if (!_isNew)
        {
            // Al editar, la contraseña es opcional (solo se cambia si se escribe)
            PasswordLabel.Text = "NUEVA CONTRASEÑA (opcional)";
            RepeatLabel.Text = "REPETIR NUEVA CONTRASEÑA";
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var username = UsernameBox.Text.Trim();
        var fullName = FullNameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName))
        {
            ShowError("El nombre de usuario y el nombre completo son obligatorios.");
            return;
        }

        var password = PasswordBox.Password;
        var repeat = RepeatPasswordBox.Password;

        var changePassword = !string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(repeat);

        if (_isNew && string.IsNullOrWhiteSpace(password))
        {
            ShowError("Debes asignar una contraseña para el nuevo usuario.");
            return;
        }

        if (changePassword)
        {
            if (password.Length < 6)
            {
                ShowError("La contraseña debe tener al menos 6 caracteres.");
                return;
            }

            if (password != repeat)
            {
                ShowError("Las contraseñas no coinciden.");
                return;
            }
        }

        _user.Username = username;
        _user.FullName = fullName;
        _user.Role = RoleCombo.SelectedIndex == 0 ? UserRole.Administrator : UserRole.Cashier;
        _user.IsActive = ActiveCheck.IsChecked == true;

        var ok = _isNew
            ? await _auth.CreateUserAsync(_user, password)
            : await _auth.UpdateUserAsync(_user, changePassword ? password : null);

        if (!ok)
        {
            ShowError(_isNew
                ? "No se pudo crear el usuario. Verifica que el nombre de usuario no exista."
                : "No se pudo actualizar el usuario.");
            return;
        }

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}