using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Editor de proveedores (crear / editar / eliminar).
/// </summary>
public partial class SupplierEditorWindow : Window
{
    private readonly ISupplierService _suppliers;
    private Supplier _supplier = new();
    private bool _isNew = true;

    public SupplierEditorWindow(IServiceProvider provider)
    {
        InitializeComponent();
        _suppliers = provider.GetRequiredService<ISupplierService>();
    }

    public void LoadSupplier(Supplier? supplier)
    {
        _isNew = supplier is null;
        _supplier = supplier ?? new Supplier { IsActive = true };
        Title = _isNew ? "Nuevo proveedor" : "Editar proveedor";

        NameBox.Text = _supplier.Name;
        CompanyBox.Text = _supplier.Company;
        PhoneBox.Text = _supplier.Phone;
        EmailBox.Text = _supplier.Email;
        AddressBox.Text = _supplier.Address;
        NotesBox.Text = _supplier.Notes;
        ActiveCheck.IsChecked = _supplier.IsActive;

        if (!_isNew)
            DeleteButton.Visibility = Visibility.Visible;
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text.Trim()))
        {
            ShowError("El nombre del proveedor es obligatorio.");
            return;
        }

        _supplier.Name = NameBox.Text.Trim();
        _supplier.Company = CompanyBox.Text.Trim();
        _supplier.Phone = PhoneBox.Text.Trim();
        _supplier.Email = EmailBox.Text.Trim();
        _supplier.Address = AddressBox.Text.Trim();
        _supplier.Notes = NotesBox.Text.Trim();
        _supplier.IsActive = ActiveCheck.IsChecked == true;

        if (_isNew)
            await _suppliers.CreateAsync(_supplier);
        else
            await _suppliers.UpdateAsync(_supplier);

        DialogResult = true;
        Close();
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_isNew) return;

        if (MessageBox.Show($"¿Eliminar al proveedor '{_supplier.Name}'?", "Confirmar eliminación",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await _suppliers.DeleteAsync(_supplier.Id);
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