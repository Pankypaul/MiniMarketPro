using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Editor de clientes (crear / editar / eliminar).
/// </summary>
public partial class CustomerEditorWindow : Window
{
    private readonly ICustomerService _customers;
    private Customer _customer = new();
    private bool _isNew = true;

    public CustomerEditorWindow(IServiceProvider provider)
    {
        InitializeComponent();
        _customers = provider.GetRequiredService<ICustomerService>();
    }

    public void LoadCustomer(Customer? customer)
    {
        _isNew = customer is null;
        _customer = customer ?? new Customer { IsActive = true };
        Title = _isNew ? "Nuevo cliente" : "Editar cliente";

        NameBox.Text = _customer.Name;
        RutBox.Text = _customer.Rut ?? string.Empty;
        PhoneBox.Text = _customer.Phone;
        EmailBox.Text = _customer.Email;
        AddressBox.Text = _customer.Address;
        NotesBox.Text = _customer.Notes;
        ActiveCheck.IsChecked = _customer.IsActive;

        if (!_isNew)
            DeleteButton.Visibility = Visibility.Visible;
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowError("El nombre del cliente es obligatorio.");
            return;
        }

        var rut = RutBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(rut) && !RutValidator.IsValid(rut))
        {
            ShowError("El RUT ingresado no es válido (revisa el dígito verificador).");
            return;
        }

        _customer.Name = name;
        _customer.Rut = string.IsNullOrWhiteSpace(rut) ? null : rut;
        _customer.Phone = PhoneBox.Text.Trim();
        _customer.Email = EmailBox.Text.Trim();
        _customer.Address = AddressBox.Text.Trim();
        _customer.Notes = NotesBox.Text.Trim();
        _customer.IsActive = ActiveCheck.IsChecked == true;

        if (_isNew)
            await _customers.CreateAsync(_customer);
        else
            await _customers.UpdateAsync(_customer);

        DialogResult = true;
        Close();
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_isNew) return;

        if (MessageBox.Show($"¿Eliminar al cliente '{_customer.Name}'?", "Confirmar eliminación",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await _customers.DeleteAsync(_customer.Id);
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